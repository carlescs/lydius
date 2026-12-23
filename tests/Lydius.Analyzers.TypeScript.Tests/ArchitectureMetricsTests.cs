using Lydius.Analyzers.TypeScript;
using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Core.Analysis;

namespace Lydius.Analyzers.TypeScript.Tests;

public sealed class ArchitectureMetricsTests
{
    [Fact]
    public async Task Computes_coupling_and_cohesion_for_typescript_modules_and_classes()
    {
        var dir = Directory.CreateTempSubdirectory("lydius-ts-arch-");
        try
        {
            Directory.CreateDirectory(Path.Combine(dir.FullName, "domain"));
            Directory.CreateDirectory(Path.Combine(dir.FullName, "services"));

            await File.WriteAllTextAsync(Path.Combine(dir.FullName, "domain", "order.ts"), """
                export interface OrderRepository {
                    find(id: number): Order;
                }

                export class Order {
                    id: number = 0;
                }
                """, TestContext.Current.CancellationToken);

            await File.WriteAllTextAsync(Path.Combine(dir.FullName, "services", "orderService.ts"), """
                import { Order, OrderRepository } from '../domain/order';

                export class OrderService {
                    private calls = 0;
                    private tag = '';

                    constructor(private readonly repo: OrderRepository) {}

                    getOrder(id: number): Order {
                        this.calls++;
                        return this.repo.find(id);
                    }

                    callCount(): number {
                        return this.calls;
                    }

                    getTag(): string {
                        return this.tag;
                    }
                }
                """, TestContext.Current.CancellationToken);

            var workspace = new Workspace(dir.FullName);
            var analyzer = new TypeScriptAnalyzer(Array.Empty<ITypeScriptRule>());
            var result = await analyzer.ScanAsync(workspace, AnalyzerOptions.Default, TestContext.Current.CancellationToken);

            var metrics = result.ArchitectureMetrics;
            Assert.NotNull(metrics);

            var orderService = Assert.Single(metrics.Types, t => t.Name == "OrderService");
            Assert.Equal("services", orderService.Namespace);
            Assert.Equal("class", orderService.Kind);
            Assert.Equal(2, orderService.EfferentCoupling); // Order + OrderRepository
            Assert.Equal(2, orderService.Lcom4); // {getOrder, callCount} on calls/repo; {getTag} on tag

            var order = Assert.Single(metrics.Types, t => t.Name == "Order");
            Assert.Equal(2, order.AfferentCoupling); // OrderRepository + OrderService

            var domainMod = Assert.Single(metrics.Modules, m => m.Name == "domain");
            Assert.Equal(2, domainMod.TypeCount);
            Assert.Equal(1, domainMod.AbstractTypeCount);
            Assert.Equal(0.5, domainMod.Abstractness);
            Assert.Equal(1, domainMod.AfferentCoupling);
            Assert.Equal(0, domainMod.EfferentCoupling);
            Assert.Equal(0.0, domainMod.Instability);
            Assert.Equal(0.5, domainMod.Distance);

            var servicesMod = Assert.Single(metrics.Modules, m => m.Name == "services");
            Assert.Equal(1, servicesMod.TypeCount);
            Assert.Equal(0, servicesMod.AbstractTypeCount);
            Assert.Equal(0, servicesMod.AfferentCoupling);
            Assert.Equal(1, servicesMod.EfferentCoupling);
            Assert.Equal(1.0, servicesMod.Instability);
            Assert.Equal(0.0, servicesMod.Distance);
        }
        finally
        {
            dir.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task Counts_merged_declarations_once()
    {
        var dir = Directory.CreateTempSubdirectory("lydius-ts-merged-");
        try
        {
            await File.WriteAllTextAsync(Path.Combine(dir.FullName, "blob.ts"), """
                export interface Blob { size: number; }
                export class Blob { read() { return this.size; } }
                """, TestContext.Current.CancellationToken);

            var workspace = new Workspace(dir.FullName);
            var analyzer = new TypeScriptAnalyzer(Array.Empty<ITypeScriptRule>());
            var result = await analyzer.ScanAsync(workspace, AnalyzerOptions.Default, TestContext.Current.CancellationToken);

            var type = Assert.Single(result.ArchitectureMetrics!.Types);
            Assert.Equal(("Blob", "class"), (type.Name, type.Kind));
        }
        finally
        {
            dir.Delete(recursive: true);
        }
    }
}
