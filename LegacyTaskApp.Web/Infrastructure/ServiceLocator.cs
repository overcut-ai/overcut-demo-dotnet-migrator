using System;
using Microsoft.Extensions.DependencyInjection;

namespace LegacyTaskApp.Web.Infrastructure
{
    // Pitfall: static service resolution bypasses DI and is untestable
    public static class ServiceLocator
    {
        public static IServiceProvider Current { get; set; }

        public static T GetService<T>() =>
            (T)Current.GetService(typeof(T));
    }
}
