using Orchestra.Component.DependencyInjection;
using Orchestra.Component.DependencyInjection.Exception;
using Orchestra.Contracts.Service;
using Xunit;

namespace Orchestra.Tests.Component.DependencyInjection;

public class DependencyInjectionParityTests
{
    public interface IPaymentGateway
    {
        string Name { get; }
    }

    public sealed class StripeGateway : IPaymentGateway
    {
        public string Name => "stripe";
        public static string GetDefaultIndexName() => "stripe_static";
        public static int GetDefaultPriority() => 50;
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

    public interface IGreeter
    {
        string Greet(string name);
    }

    public sealed class BaseGreeter : IGreeter
    {
        public string Greet(string name) => $"Hello, {name}";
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
        Assert.Equal(2, composite.Gateways.Count);
        Assert.Equal("stripe", composite.Gateways[0].Name);
        Assert.Equal("paypal", composite.Gateways[1].Name);
    }

    [Fact]
    public void TaggedIterator_InjectsIndexedDictionary_UsingIndexAttributeAndFallbackMethod()
    {
        var container = new ContainerBuilder();
        container.Register<StripeGateway>()
            .AddTag("app.payment_gateway");
        container.Register<PayPalGateway>()
            .AddTag("app.payment_gateway", new Dictionary<string, object?> { ["provider"] = "pp" });
        container.Register<KeyedGatewayConsumer>();

        container.Compile();

        var consumer = container.Get<KeyedGatewayConsumer>();
        Assert.True(consumer.Gateways.ContainsKey("stripe_static"));
        Assert.True(consumer.Gateways.ContainsKey("pp"));
        Assert.IsType<StripeGateway>(consumer.Gateways["stripe_static"]);
        Assert.IsType<PayPalGateway>(consumer.Gateways["pp"]);
    }

    [Fact]
    public void AutowireLocator_ResolvesServicesLazilyByKey()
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
        container.Compile();

        var consumer = container.Get<LazyGatewayConsumer>();
        Assert.Empty(instantiated);
        Assert.True(consumer.Locator.Has("stripe"));
        Assert.False(consumer.Locator.Has("unknown"));

        var paypal = consumer.Locator.Get("paypal");
        Assert.Equal("paypal", paypal.Name);
        Assert.Equal(["paypal"], instantiated);
        Assert.Throws<ServiceNotFoundException>(() => consumer.Locator.Get("unknown"));
    }

    [Fact]
    public void Decorate_AppliesDecoratorsInDescendingPriorityOrder()
    {
        var container = new ContainerBuilder();
        container.Register<IGreeter, BaseGreeter>();

        // Register lower priority first, higher priority second
        container.Decorate<IGreeter>((inner, _) => new PrefixGreeter(inner, "[Low]"), priority: 10);
        container.Decorate<IGreeter>((inner, _) => new PrefixGreeter(inner, "[High]"), priority: 100);

        container.Compile();

        var greeter = container.Get<IGreeter>();
        // Highest priority wraps outermost: [High]([Low](Hello, World))
        Assert.Equal("[High] [Low] Hello, World", greeter.Greet("World"));
    }
    
    public sealed class TypeBasedLocatorConsumer(
        [AutowireLocator(typeof(IPaymentGateway), defaultIndexMethod: nameof(StripeGateway.GetDefaultIndexName))]
        IServiceLocator<IPaymentGateway> locator)
    {
        public IServiceLocator<IPaymentGateway> Locator { get; } = locator;
    }

    [Fact]
    public void RegisterForAutoconfiguration_AutomaticallyTagsImplementations()
    {
        var container = new ContainerBuilder();
        container.RegisterForAutoconfiguration<IPaymentGateway>()
            .AddTag("app.payment_gateway", new Dictionary<string, object?> { ["priority"] = 5 });

        container.Register<StripeGateway>();
        container.Register<PayPalGateway>();
        container.Register<CompositeGateway>();

        container.Compile();

        var composite = container.Get<CompositeGateway>();
        Assert.Equal(2, composite.Gateways.Count);
    }

    [Fact]
    public void AutowireLocator_WithServiceType_ResolvesAssignableServices()
    {
        var container = new ContainerBuilder();
        container.Register<StripeGateway>();
        container.Register<PayPalGateway>();
        container.Register<TypeBasedLocatorConsumer>();

        container.Compile();

        var consumer = container.Get<TypeBasedLocatorConsumer>();
        Assert.True(consumer.Locator.Has("stripe_static"));
        Assert.True(consumer.Locator.Has(nameof(PayPalGateway)));
        Assert.IsType<StripeGateway>(consumer.Locator.Get("stripe_static"));
    }

    private sealed class PrefixGreeter(IGreeter inner, string prefix) : IGreeter
    {
        public string Greet(string name) => $"{prefix} {inner.Greet(name)}";
    }
}
