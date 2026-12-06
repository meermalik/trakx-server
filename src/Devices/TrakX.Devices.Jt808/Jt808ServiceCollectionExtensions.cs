using Microsoft.Extensions.DependencyInjection;
using TrakX.Devices.Abstractions;

namespace TrakX.Devices.Jt808;

public static class Jt808ServiceCollectionExtensions
{
    /// <summary>Registers the JT/T 808-2013 (0x7E) protocol plugin. Parser not implemented yet.</summary>
    public static IServiceCollection AddJt808Protocol(this IServiceCollection services) => services;
}
