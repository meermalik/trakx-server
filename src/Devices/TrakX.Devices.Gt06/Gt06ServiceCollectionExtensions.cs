using Microsoft.Extensions.DependencyInjection;
using TrakX.Devices.Abstractions;

namespace TrakX.Devices.Gt06;

public static class Gt06ServiceCollectionExtensions
{
    /// <summary>Registers the GT06 family (78 78 / 79 79) protocol plugin. Parser not implemented yet.</summary>
    public static IServiceCollection AddGt06Protocol(this IServiceCollection services) => services;
}
