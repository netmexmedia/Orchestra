using Microsoft.EntityFrameworkCore;
using Orchestra.Bridge.EntityFrameworkCore;
using Orchestra.Bridge.EntityFrameworkCore.Attribute;
using Orchestra.Bridge.EntityFrameworkCore.Profiling;
using Orchestra.Bridge.EntityFrameworkCore.Repository;
using Orchestra.Bundle.EntityFrameworkBundle.DependencyInjection.Compiler;
using Orchestra.Component.DependencyInjection;
using Xunit;

namespace Orchestra.Tests.Bridge.EntityFrameworkCore;

public class EntityFrameworkParityTests
{
    [Entity("parity_authors", repositoryClass: typeof(AuthorRepository))]
    public sealed class Author
    {
        [Id]
        [GeneratedValue]
        public int Id { get; set; }

        [Column(length: 120)]
        public string Name { get; set; } = string.Empty;

        [OneToOne(inversedBy: nameof(AuthorProfile.Author))]
        public AuthorProfile? Profile { get; set; }

        [OneToMany(mappedBy: nameof(Article.Author))]
        public List<Article> Articles { get; set; } = [];
    }

    [Entity("parity_author_profiles")]
    public sealed class AuthorProfile
    {
        [Id]
        [GeneratedValue]
        public int Id { get; set; }

        [Column(length: 255)]
        public string Bio { get; set; } = string.Empty;

        [OneToOne(mappedBy: nameof(Author.Profile))]
        [JoinColumn(name: "author_id", nullable: false)]
        public Author Author { get; set; } = null!;
    }

    [Entity("parity_articles")]
    public sealed class Article
    {
        [Id]
        [GeneratedValue]
        public int Id { get; set; }

        [Column(length: 200)]
        public string Title { get; set; } = string.Empty;

        [ManyToOne(inversedBy: nameof(Author.Articles))]
        [JoinColumn(name: "author_id", nullable: false)]
        public Author Author { get; set; } = null!;

        [ManyToMany(inversedBy: nameof(Tag.Articles), joinTable: "parity_article_tags")]
        public List<Tag> Tags { get; set; } = [];
    }

    [Entity("parity_tags")]
    public sealed class Tag
    {
        [Id]
        [GeneratedValue]
        public int Id { get; set; }

        [Column(length: 60)]
        public string Label { get; set; } = string.Empty;

        [ManyToMany(mappedBy: nameof(Article.Tags))]
        public List<Article> Articles { get; set; } = [];
    }

    public sealed class AuthorRepository(OrchestraEntityManager em) : EntityRepository<Author>(em)
    {
        public Task<Author?> FindByNameAsync(string name)
            => FindOneByAsync(a => a.Name == name);
    }

    [Fact]
    public async Task Relationships_Repositories_AndQueryInterceptor_WorkEndToEnd()
    {
        var logger = new InMemoryDbQueryLogger();
        var interceptor = new OrchestraDbCommandInterceptor(logger);

        var dbPath = Path.Combine(Path.GetTempPath(), $"orchestra_rel_{Guid.NewGuid():N}.db");
        var options = new DbContextOptionsBuilder<OrchestraEntityManager>()
            .UseSqlite($"Data Source={dbPath}")
            .AddInterceptors(interceptor)
            .Options;

        try
        {
            await using var em = new OrchestraEntityManager(options, typeof(EntityFrameworkParityTests).Assembly);
            await em.Database.EnsureCreatedAsync();

            var container = new ContainerBuilder();
            container.RegisterInstance(em);
            container.AddCompilerPass(new RegisterRepositoriesPass(typeof(EntityFrameworkParityTests).Assembly));
            container.Compile();

            var authorRepo = container.Get<AuthorRepository>();
            var genericAuthorRepo = container.Get<IEntityRepository<Author>>();
            Assert.Same(authorRepo, genericAuthorRepo);

            var tag1 = new Tag { Label = "dotnet" };
            var tag2 = new Tag { Label = "symfony" };
            var author = new Author
            {
                Name = "Fabien",
                Profile = new AuthorProfile { Bio = "Creator of Symfony" },
                Articles =
                [
                    new Article { Title = "Orchestra Architecture", Tags = [tag1, tag2] },
                    new Article { Title = "Doctrine Patterns", Tags = [tag1] }
                ]
            };

            authorRepo.Add(author);
            await em.FlushAsync();

            em.ChangeTracker.Clear();

            var loadedAuthor = await authorRepo.FindByNameAsync("Fabien");
            Assert.NotNull(loadedAuthor);
            Assert.Equal(1, await authorRepo.CountAsync());

            var articleRepo = container.Get<IEntityRepository<Article>>();
            Assert.Equal(2, await articleRepo.CountAsync());

            var loadedArticles = await articleRepo.CreateQueryBuilder()
                .Include(a => a.Author)
                .ThenInclude(a => a.Profile)
                .Include(a => a.Tags)
                .OrderBy(a => a.Title)
                .ToListAsync();

            Assert.Equal(2, loadedArticles.Count);
            Assert.Equal("Fabien", loadedArticles[0].Author.Name);
            Assert.Equal("Creator of Symfony", loadedArticles[0].Author.Profile?.Bio);
            Assert.Single(loadedArticles[0].Tags);
            Assert.Equal(2, loadedArticles[1].Tags.Count);

            Assert.NotEmpty(logger.Queries);
            Assert.Contains(logger.Queries, q => q.Sql.Contains("parity_articles", StringComparison.OrdinalIgnoreCase));
            Assert.All(logger.Queries, q => Assert.False(q.IsError));
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            if (File.Exists(dbPath))
                File.Delete(dbPath);
        }
    }
}
