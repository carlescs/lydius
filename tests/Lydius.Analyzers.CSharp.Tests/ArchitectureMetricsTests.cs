using Lydius.Analyzers.CSharp;
using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Analysis;

namespace Lydius.Analyzers.CSharp.Tests;

public sealed class ArchitectureMetricsTests
{
    [Fact]
    public async Task Computes_coupling_and_cohesion_at_type_and_namespace_level()
    {
        var dir = Directory.CreateTempSubdirectory("lydius-csharp-arch-");
        try
        {
            await File.WriteAllTextAsync(Path.Combine(dir.FullName, "Domain.cs"), """
                namespace App.Domain;

                public interface IOrderRepo
                {
                    Order Find(int id);
                }

                public class Order
                {
                    public int Id { get; set; }
                }
                """, TestContext.Current.CancellationToken);

            await File.WriteAllTextAsync(Path.Combine(dir.FullName, "Service.cs"), """
                using App.Domain;

                namespace App.Services;

                public class OrderService
                {
                    private readonly IOrderRepo _repo;
                    private int _calls;
                    private string _tag = "";

                    public OrderService(IOrderRepo repo) => _repo = repo;

                    public Order GetOrder(int id)
                    {
                        _calls++;
                        return _repo.Find(id);
                    }

                    public int CallCount() => _calls;

                    public string GetTag() => _tag;
                }
                """, TestContext.Current.CancellationToken);

            var workspace = new Workspace(dir.FullName);
            var analyzer = new CSharpAnalyzer(Array.Empty<ICSharpRule>());
            var result = await analyzer.ScanAsync(workspace, AnalyzerOptions.Default, TestContext.Current.CancellationToken);

            var metrics = result.ArchitectureMetrics;
            Assert.NotNull(metrics);

            // Types: IOrderRepo, Order, OrderService
            var orderService = Assert.Single(metrics.Types, t => t.Name == "OrderService");
            Assert.Equal("App.Services", orderService.Namespace);
            Assert.Equal("class", orderService.Kind);
            Assert.Equal(2, orderService.EfferentCoupling); // IOrderRepo + Order
            Assert.Equal(0, orderService.AfferentCoupling);
            Assert.Equal(1.0, orderService.Instability);
            // GetOrder & CallCount share _calls (component 1); GetTag uses _tag (component 2) => LCOM4 = 2
            Assert.Equal(2, orderService.Lcom4);

            var order = Assert.Single(metrics.Types, t => t.Name == "Order");
            Assert.Equal(2, order.AfferentCoupling); // IOrderRepo + OrderService
            Assert.Equal(0, order.EfferentCoupling);
            Assert.Equal(0.0, order.Instability);

            // Namespaces: App.Domain (1 abstract / 2 types => A = 0.5, Ca = 1 (OrderService), Ce = 0 => I = 0, D = |0.5 + 0 - 1| = 0.5)
            var domainNs = Assert.Single(metrics.Modules, m => m.Name == "App.Domain");
            Assert.Equal(2, domainNs.TypeCount);
            Assert.Equal(1, domainNs.AbstractTypeCount);
            Assert.Equal(0.5, domainNs.Abstractness);
            Assert.Equal(1, domainNs.AfferentCoupling);
            Assert.Equal(0, domainNs.EfferentCoupling);
            Assert.Equal(0.0, domainNs.Instability);
            Assert.Equal(0.5, domainNs.Distance);

            // App.Services (0 abstract / 1 type => A = 0, Ca = 0, Ce = 2 (IOrderRepo, Order) => I = 1, D = |0 + 1 - 1| = 0)
            var servicesNs = Assert.Single(metrics.Modules, m => m.Name == "App.Services");
            Assert.Equal(1, servicesNs.TypeCount);
            Assert.Equal(0, servicesNs.AbstractTypeCount);
            Assert.Equal(0.0, servicesNs.Abstractness);
            Assert.Equal(0, servicesNs.AfferentCoupling);
            Assert.Equal(2, servicesNs.EfferentCoupling);
            Assert.Equal(1.0, servicesNs.Instability);
            Assert.Equal(0.0, servicesNs.Distance);
        }
        finally
        {
            dir.Delete(recursive: true);
        }
    }
}
