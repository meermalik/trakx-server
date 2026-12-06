using Microsoft.Extensions.DependencyInjection;
using TrakX.Devices.Abstractions;

namespace TrakX.Devices.Ais140;

public static class Ais140ServiceCollectionExtensions
{
    /// <summary>Registers the AIS-140 ASCII ($...*) protocol plugin. Parser not implemented yet.</summary>
    public static IServiceCollection AddAis140Protocol(this IServiceCollection services) => services;
}
