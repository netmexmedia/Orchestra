// using Orchestra.Component.Cache.Adapter;
// using Orchestra.Contracts.Cache.Exception;
// using Xunit;
//
// namespace Orchestra.Tests.Component.Cache;
//
// public sealed class CacheTests : IDisposable
// {
//     private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), $"orchestra-cache-tests-{Guid.NewGuid():N}");
//
//     public void Dispose()
//     {
//         if (Directory.Exists(_tempRoot))
//         {
//             Directory.Delete(_tempRoot, recursive: true);
//         }
//     }
//
//     [Theory]
//     [InlineData("")]
//     [InlineData("bad{key")]
//     [InlineData("bad}key")]
//     [InlineData("bad(key")]
//     [InlineData("bad)key")]
//     [InlineData("bad/key")]
//     [InlineData("bad\\key")]
//     [InlineData("bad@key")]
//     [InlineData("bad:key")]
//     public void KeyValidator_RejectsEmptyAndReservedCharacters(string invalidKey)
//     {
//         using var pool = new ArrayAdapter();
//
//         Assert.Throws<InvalidCacheArgumentException>(() => pool.GetItem(invalidKey));
//         Assert.Throws<InvalidCacheArgumentException>(() => pool.HasItem(invalidKey));
//         Assert.Throws<InvalidCacheArgumentException>(() => pool.DeleteItem(invalidKey));
//     }
//
//     [Fact]
//     public void ArrayAdapter_BasicCrud_NullValues_AndBatchOperations()
//     {
//         using var pool = new ArrayAdapter();
//
//         var miss = pool.GetItem("user_42");
//         Assert.False(miss.IsHit);
//         Assert.Null(miss.Get());
//         Assert.False(pool.HasItem("user_42"));
//
//         miss.Set("Alice");
//         Assert.True(pool.Save(miss));
//         Assert.True(pool.HasItem("user_42"));
//
//         var hit = pool.GetItem("user_42");
//         Assert.True(hit.IsHit);
//         Assert.Equal("Alice", hit.Get<string>());
//
//         var nullItem = pool.GetItem("nullable_key");
//         nullItem.Set(null);
//         pool.Save(nullItem);
//         var nullHit = pool.GetItem("nullable_key");
//         Assert.True(nullHit.IsHit);
//         Assert.Null(nullHit.Get());
//
//         var batch = pool.GetItems(["user_42", "nullable_key", "missing"]);
//         Assert.Equal(3, batch.Count);
//         Assert.True(batch["user_42"].IsHit);
//         Assert.True(batch["nullable_key"].IsHit);
//         Assert.False(batch["missing"].IsHit);
//
//         Assert.True(pool.DeleteItems(["user_42", "nullable_key"]));
//         Assert.False(pool.HasItem("user_42"));
//         Assert.False(pool.HasItem("nullable_key"));
//     }
//
//     [Fact]
//     public void ArrayAdapter_StoreSerialized_IsolatesMutatedReferenceTypes()
//     {
//         using var serializedPool = new ArrayAdapter(storeSerialized: true);
//         var list = new List<string> { "a", "b" };
//
//         var item = serializedPool.GetItem("list");
//         item.Set(list);
//         serializedPool.Save(item);
//
//         list.Add("c");
//
//         var fetched = serializedPool.GetItem("list").Get<List<string>>();
//         Assert.NotNull(fetched);
//         Assert.Equal(["a", "b"], fetched);
//
//         fetched.Add("d");
//         var fetchedAgain = serializedPool.GetItem("list").Get<List<string>>();
//         Assert.Equal(["a", "b"], fetchedAgain);
//     }
//
//     [Fact]
//     public void ArrayAdapter_MaxItems_EvictsLeastRecentlyUsed()
//     {
//         using var pool = new ArrayAdapter(storeSerialized: false, maxItems: 2);
//
//         pool.Save(pool.GetItem("k1").Set(1));
//         pool.Save(pool.GetItem("k2").Set(2));
//
//         Assert.Equal(1, pool.GetItem("k1").Get<int>());
//
//         pool.Save(pool.GetItem("k3").Set(3));
//
//         Assert.True(pool.HasItem("k1"));
//         Assert.False(pool.HasItem("k2"));
//         Assert.True(pool.HasItem("k3"));
//     }
//
//     [Fact]
//     public void DeferredItems_AreVisibleBeforeCommit_AndPersistedOnCommit()
//     {
//         using var pool = new ArrayAdapter();
//
//         var item = pool.GetItem("deferred_key").Set("pending");
//         Assert.True(pool.SaveDeferred(item));
//
//         Assert.True(pool.HasItem("deferred_key"));
//         Assert.Equal("pending", pool.GetItem("deferred_key").Get<string>());
//
//         Assert.True(pool.Commit());
//         Assert.Equal("pending", pool.GetItem("deferred_key").Get<string>());
//     }
//
//     [Fact]
//     public void Expiration_RespectsTimeProvider_AndDefaultLifetime()
//     {
//         var clock = new ManualTimeProvider(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));
//         using var pool = new ArrayAdapter(defaultLifetime: TimeSpan.FromMinutes(5), timeProvider: clock);
//
//         pool.Save(pool.GetItem("default_ttl").Set("v1"));
//         pool.Save(pool.GetItem("custom_ttl").Set("v2").ExpiresAfter(30));
//         pool.Save(pool.GetItem("no_ttl").Set("v3").ExpiresAt(null));
//
//         clock.Advance(TimeSpan.FromSeconds(31));
//         Assert.True(pool.HasItem("default_ttl"));
//         Assert.False(pool.HasItem("custom_ttl"));
//         Assert.True(pool.HasItem("no_ttl"));
//
//         clock.Advance(TimeSpan.FromMinutes(5));
//         Assert.False(pool.HasItem("default_ttl"));
//         Assert.True(pool.HasItem("no_ttl"));
//     }
//
//     [Fact]
//     public void FilesystemAdapter_PersistsAcrossInstances_AndPrunesExpiredFiles()
//     {
//         var clock = new ManualTimeProvider(new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero));
//
//         using (var writer = new FilesystemAdapter("ns1", directory: _tempRoot, timeProvider: clock))
//         {
//             writer.Save(writer.GetItem("persist").Set(new SamplePayload("orchestra", 10)));
//             writer.Save(writer.GetItem("ephemeral").Set("temp").ExpiresAfter(TimeSpan.FromSeconds(10)));
//         }
//
//         using var reader = new FilesystemAdapter("ns1", directory: _tempRoot, timeProvider: clock);
//         var hit = reader.GetItem("persist");
//         Assert.True(hit.IsHit);
//         Assert.Equal(new SamplePayload("orchestra", 10), hit.Get<SamplePayload>());
//
//         clock.Advance(TimeSpan.FromSeconds(15));
//         Assert.True(reader.Prune());
//         Assert.False(reader.HasItem("ephemeral"));
//         Assert.True(reader.HasItem("persist"));
//
//         Assert.True(reader.Clear());
//         Assert.False(reader.HasItem("persist"));
//     }
//
//     [Fact]
//     public void NullAdapter_AlwaysMisses_AndExecutesGetCallbacks()
//     {
//         using var pool = new NullAdapter();
//
//         pool.Save(pool.GetItem("k").Set("ignored"));
//         Assert.False(pool.HasItem("k"));
//         Assert.False(pool.GetItem("k").IsHit);
//
//         var calls = 0;
//         var v1 = pool.Get("k", _ => ++calls);
//         var v2 = pool.Get("k", _ => ++calls);
//         Assert.Equal(1, v1);
//         Assert.Equal(2, v2);
//     }
//
//     [Fact]
//     public void ChainAdapter_BackfillsUpperLayers_OnLowerLayerHit()
//     {
//         var l1 = new ArrayAdapter(storeSerialized: false);
//         var l2 = new FilesystemAdapter("chain", directory: _tempRoot);
//         using var chain = new ChainAdapter([l1, l2]);
//
//         l2.Save(l2.GetItem("shared").Set("from_disk").ExpiresAfter(TimeSpan.FromMinutes(10)));
//         Assert.False(l1.HasItem("shared"));
//
//         var hit = chain.GetItem("shared");
//         Assert.True(hit.IsHit);
//         Assert.Equal("from_disk", hit.Get<string>());
//         Assert.True(l1.HasItem("shared"));
//
//         Assert.True(chain.DeleteItem("shared"));
//         Assert.False(l1.HasItem("shared"));
//         Assert.False(l2.HasItem("shared"));
//     }
//
//     [Fact]
//     public void TagAwareAdapter_InvalidatesOnlyMatchingTaggedItems()
//     {
//         using var inner = new ArrayAdapter();
//         using var pool = new TagAwareAdapter(inner);
//
//         var post1 = pool.GetItem("post_1").Set("Post 1").Tag("posts", "author_1");
//         var post2 = pool.GetItem("post_2").Set("Post 2").Tag("posts", "author_2");
//         var profile = pool.GetItem("profile").Set("Site Profile").Tag("settings");
//
//         pool.Save(post1);
//         pool.Save(post2);
//         pool.Save(profile);
//
//         Assert.True(pool.InvalidateTags("author_1"));
//         Assert.False(pool.HasItem("post_1"));
//         Assert.True(pool.HasItem("post_2"));
//         Assert.True(pool.HasItem("profile"));
//
//         Assert.True(pool.InvalidateTags("posts"));
//         Assert.False(pool.HasItem("post_2"));
//         Assert.True(pool.HasItem("profile"));
//     }
//
//     [Fact]
//     public async Task StampedeProtection_DeduplicatesConcurrentMisses_AndSupportsBetaInfinity()
//     {
//         using var pool = new ArrayAdapter();
//         var computations = 0;
//
//         var tasks = Enumerable.Range(0, 16)
//             .Select(_ => pool.GetAsync("expensive", async (item, ct) =>
//             {
//                 Interlocked.Increment(ref computations);
//                 await Task.Delay(30, ct);
//                 item.ExpiresAfter(TimeSpan.FromMinutes(5));
//                 return "computed_value";
//             }))
//             .ToArray();
//
//         var results = await Task.WhenAll(tasks);
//
//         Assert.All(results, r => Assert.Equal("computed_value", r));
//         Assert.Equal(1, computations);
//
//         var forced = await pool.GetAsync("expensive", (_, _) =>
//         {
//             Interlocked.Increment(ref computations);
//             return Task.FromResult("recomputed_value");
//         }, beta: double.PositiveInfinity);
//
//         Assert.Equal("recomputed_value", forced);
//         Assert.Equal(2, computations);
//     }
//
//     [Fact]
//     public void TraceableAdapter_RecordsHitsMissesAndResets()
//     {
//         using var traceable = new TraceableAdapter(new ArrayAdapter());
//
//         var miss = traceable.GetItem("k1");
//         Assert.False(miss.IsHit);
//         traceable.Save(miss.Set("v1"));
//         Assert.True(traceable.GetItem("k1").IsHit);
//
//         Assert.Equal(1, traceable.Hits);
//         Assert.Equal(1, traceable.Misses);
//         Assert.Equal(3, traceable.Calls.Count);
//
//         traceable.Reset();
//         Assert.Empty(traceable.Calls);
//         Assert.Equal(0, traceable.Hits);
//         Assert.Equal(0, traceable.Misses);
//         Assert.False(traceable.HasItem("k1"));
//     }
//
//     private sealed record SamplePayload(string Name, int Version);
//
//     private sealed class ManualTimeProvider(DateTimeOffset initialUtcNow) : TimeProvider
//     {
//         private DateTimeOffset _utcNow = initialUtcNow;
//
//         public override DateTimeOffset GetUtcNow() => _utcNow;
//
//         public void Advance(TimeSpan delta) => _utcNow = _utcNow.Add(delta);
//     }
// }
