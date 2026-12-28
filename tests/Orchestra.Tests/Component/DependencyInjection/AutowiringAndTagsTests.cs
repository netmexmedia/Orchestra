using Orchestra.Component.DependencyInjection;
using Orchestra.Component.DependencyInjection.Exception;
using Orchestra.Contracts.Service;
using Xunit;

namespace Orchestra.Tests.Component.DependencyInjection;

public sealed class AutowiringAndTagsTests
{
    public interface IPaymentGateway { string Name { get; } }

    public sealed class StripeGateway : IPaymentGateway
    {
        public string Name => "stripe";
        public static string GetDefaultIndexName() => "stripe_static";
    }

    public sealed class PayPalGateway : IPaymentGateway
    {
        public string Name => "paypal";
    }

    public sealed class CompositeGateway(
        [TaggedIterator("app.payment_gateway", exclude: [nameof(CompositeGateway)])]
        IEnumerable<IPaymentGateway> gateways) : IPaymentGateway
    {
        public IReadOnlyList<IPaymentGateway> Gateways { get; } = gateways.ToList();
        public string Name => "composite";
    }

    public sealed class KeyedGatewayConsumer(
        [TaggedIterator("app.payment_gateway", indexAttribute: "provider", defaultIndexMethod: nameof(StripeGateway.GetDefaultIndexName))]
        IReadOnlyDictionary<string, IPaymentGateway> gateways)
    {
        public IReadOnlyDictionary<string, IPaymentGateway> Gateways { get; } = gateways;
    }

    public sealed class LazyGatewayConsumer(
        [AutowireLocator("app.payment_gateway", indexAttribute: "provider")]
        IServiceLocator<IPaymentGateway> locator)
    {
        public IServiceLocator<IPaymentGateway> Locator { get; } = locator;
    }

    public sealed class TypeBasedLocatorConsumer(
        [AutowireLocator(typeof(IPaymentGateway), defaultIndexMethod: nameof(StripeGateway.GetDefaultIndexName))]
        IServiceLocator<IPaymentGateway> locator)
    {
        public IServiceLocator<IPaymentGateway> Locator { get; } = locator;
    }

    public sealed class TargetedPaymentRouter(
        [Target("PayPalGateway")] IPaymentGateway primary,
        [Autowire(service: typeof(StripeGateway))] IPaymentGateway fallback)
    {
        public IPaymentGateway Primary { get; } = primary;
        public IPaymentGateway Fallback { get; } = fallback;
    }

    public sealed class SubscriberConsumer(IServiceLocator<object> locator) : IServiceSubscriber
    {
        public IServiceLocator<object> Locator { get; } = locator;

        [SubscribedService("paypal", typeof(PayPalGateway))]
        public IPaymentGateway PayPal => (IPaymentGateway)Locator.Get("paypal");
        
        public static IReadOnlyList<SubscribedService> GetSubscribedServices() =>
            [new SubscribedService("stripe", typeof(StripeGateway))];
    }

    public sealed class ExplicitArgsAndDefaultService(string host, int port, bool useTls = true)
    {
        public string Host { get; } = host;
        public int Port { get; } = port;
        public bool UseTls { get; } = useTls;
    }

    public sealed class TypedParamAndEnvService(
        [Autowire(param: "app.name")] string appName,
        [Autowire(param: "%app.timeout%")] TimeSpan timeout,
        [Autowire(param: "app.tenant_id")] Guid? tenantId,
        [Autowire(env: "ORCHESTRA_TEST_VAR")] string envValue)
    {
        public string AppName { get; } = appName;
        public TimeSpan Timeout { get; } = timeout;
        public Guid? TenantId { get; } = tenantId;
        public string EnvValue { get; } = envValue;
    }

    [Fact]
    public void TaggedIterator_InjectsSortedServices_AndRespectsExclude()
    {
        var container = new ContainerBuilder();
        container.Register<PayPalGateway>()
            .AddTag("app.payment_gateway", new Dictionary<string, object?> { ["priority"] = 10 });
        container.Register<StripeGateway>()
            .AddTag("app.payment_gateway", new Dictionary<string, object?> { ["priority"] = 100 });
        container.Register<CompositeGateway>()
            .AddTag("app.payment_gateway", new Dictionary<string, object?> { ["priority"] = 200 });
        container.Compile();

        var composite = container.Get<CompositeGateway>();
        Assert.Equal(["stripe", "paypal"], composite.Gateways.Select(g => g.Name));
    }

    [Fact]
    public void TaggedIterator_InjectsIndexedDictionary_UsingIndexAttributeAndFallbackMethod()
    {
        var container = new ContainerBuilder();
        container.Register<StripeGateway>().AddTag("app.payment_gateway");
        container.Register<PayPalGateway>().AddTag("app.payment_gateway", new Dictionary<string, object?> { ["provider"] = "pp" });
        container.Register<KeyedGatewayConsumer>();
        container.Compile();

        var consumer = container.Get<KeyedGatewayConsumer>();
        Assert.IsType<StripeGateway>(consumer.Gateways["stripe_static"]);
        Assert.IsType<PayPalGateway>(consumer.Gateways["pp"]);
    }

    [Fact]
    public void AutowireLocator_ResolvesLazilyByTagAndByServiceType()
    {
        var instantiated = new List<string>();
        var container = new ContainerBuilder();

        container.Register<StripeGateway>(_ =>
        {
            instantiated.Add("stripe");
            return new StripeGateway();
        }).AddTag("app.payment_gateway", new Dictionary<string, object?> { ["provider"] = "stripe" });

        container.Register<PayPalGateway>(_ =>
        {
            instantiated.Add("paypal");
            return new PayPalGateway();
        }).AddTag("app.payment_gateway", new Dictionary<string, object?> { ["provider"] = "paypal" });

        container.Register<LazyGatewayConsumer>();
        container.Register<TypeBasedLocatorConsumer>();
        container.Compile();

        var tagConsumer = container.Get<LazyGatewayConsumer>();
        Assert.Empty(instantiated);
        Assert.True(tagConsumer.Locator.Has("stripe"));
        Assert.False(tagConsumer.Locator.Has("unknown"));
        Assert.Equal("paypal", tagConsumer.Locator.Get("paypal").Name);
        Assert.Equal(["paypal"], instantiated);
        Assert.Throws<ServiceNotFoundException>(() => tagConsumer.Locator.Get("unknown"));

        var typeConsumer = container.Get<TypeBasedLocatorConsumer>();
        Assert.True(typeConsumer.Locator.Has("stripe_static"));
        Assert.True(typeConsumer.Locator.Has(nameof(PayPalGateway)));
    }

    [Fact]
    public void Target_AutowireService_AndServiceSubscriber_ResolveSpecificServices()
    {
        var container = new ContainerBuilder();
        container.Register<StripeGateway>();
        container.Register<PayPalGateway>();
        container.Register<TargetedPaymentRouter>();
        container.Register<SubscriberConsumer>();
        container.Compile();

        var router = container.Get<TargetedPaymentRouter>();
        Assert.Equal("paypal", router.Primary.Name);
        Assert.Equal("stripe", router.Fallback.Name);

        var subscriber = container.Get<SubscriberConsumer>();
        Assert.Equal("paypal", subscriber.PayPal.Name);
        Assert.Equal("stripe", ((IPaymentGateway)subscriber.Locator.Get("stripe")).Name);
    }

    [Fact]
    public void ExplicitArguments_DefaultValues_AndTypedParameters_ResolveCleanly()
    {
        var tenantId = Guid.NewGuid();
        Environment.SetEnvironmentVariable("ORCHESTRA_TEST_VAR", "from-env");
        try
        {
            var container = new ContainerBuilder();
            container.SetParameter("db.host", "localhost");
            container.SetParameter("app.name", "Orchestra");
            container.SetParameter("app.timeout", "00:00:30");
            container.SetParameter("app.tenant_id", tenantId.ToString());
            container.SetParameter("app.secret", "%env(ORCHESTRA_TEST_VAR)%");

            container.Register<ExplicitArgsAndDefaultService>().SetArguments("%db.host%", 5432);
            container.Register<TypedParamAndEnvService>();
            container.Compile();

            var explicitSvc = container.Get<ExplicitArgsAndDefaultService>();
            Assert.Equal("localhost", explicitSvc.Host);
            Assert.Equal(5432, explicitSvc.Port);
            Assert.True(explicitSvc.UseTls);

            var typedSvc = container.Get<TypedParamAndEnvService>();
            Assert.Equal("Orchestra", typedSvc.AppName);
            Assert.Equal(TimeSpan.FromSeconds(30), typedSvc.Timeout);
            Assert.Equal(tenantId, typedSvc.TenantId);
            Assert.Equal("from-env", typedSvc.EnvValue);
            Assert.Equal("from-env", container.GetParameter("app.secret"));
        }
        finally
        {
            Environment.SetEnvironmentVariable("ORCHESTRA_TEST_VAR", null);
        }
    }
}
