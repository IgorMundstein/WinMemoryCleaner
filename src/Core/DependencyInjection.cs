// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Collections.Generic;
using System.Linq;

namespace WinMemoryCleaner
{
    public static class DependencyInjection
    {
        private static readonly Dictionary<Type, Func<object>> _factories = new Dictionary<Type, Func<object>>();
        private static readonly Dictionary<Type, object> _singletonInstances = new Dictionary<Type, object>();
        private static readonly object _lock = new object();

        public static void RegisterInstance<T>(T instance)
        {
            if (instance == null)
            {
                throw new ArgumentNullException("instance");
            }

            var key = typeof(T);

            lock (_lock)
            {
                if (_factories.ContainsKey(key) || _singletonInstances.ContainsKey(key))
                {
                    throw new InvalidOperationException(string.Format(Localizer.Culture, "{0} is already registered.", key.Name));
                }

                _singletonInstances.Add(key, instance);
            }
        }

        /// <summary>Registers a type mapping for lazy singleton creation.</summary>
        /// <typeparam name="TInterface">The interface type.</typeparam>
        /// <typeparam name="TImplementation">The implementation type.</typeparam>
        /// <exception cref="InvalidOperationException">Thrown when interface is already registered.</exception>
        public static void RegisterSingleton<TInterface, TImplementation>() where TImplementation : TInterface
        {
            var interfaceType = typeof(TInterface);
            var implementationType = typeof(TImplementation);

            lock (_lock)
            {
                if (_factories.ContainsKey(interfaceType))
                {
                    throw new InvalidOperationException(string.Format(Localizer.Culture, "{0} is already registered.", interfaceType.Name));
                }

                _singletonInstances.Add(implementationType, null);
                _factories.Add(interfaceType, () => Resolve<TImplementation>());
            }
        }

        private static object Resolve(Type type)
        {
            lock (_lock)
            {
                // Check if singleton instance already exists
                if (_singletonInstances.ContainsKey(type) && _singletonInstances[type] != null)
                {
                    return _singletonInstances[type];
                }

                Func<object> factory;
                object instance = null;

                // Try to resolve via registered factory (for interfaces)
                if (type.IsInterface && _factories.TryGetValue(type, out factory))
                {
                    instance = factory();
                }
                else if (!type.IsInterface && instance == null) // Try to create concrete type via reflection
                {
                    var constructor = type.GetConstructors().SingleOrDefault();
                    if (constructor != null)
                    {
                        var parameters = constructor.GetParameters().Select(p => Resolve(p.ParameterType)).ToArray();
                        instance = Activator.CreateInstance(type, parameters);
                    }
                }

                if (instance == null)
                {
                    throw new InvalidOperationException(string.Format(Localizer.Culture, "{0} is not registered.", type.Name));
                }

                // Cache singleton instance
                if (_singletonInstances.ContainsKey(type))
                {
                    _singletonInstances[type] = instance;
                }

                return instance;
            }
        }

        public static T Resolve<T>()
        {
            return (T)Resolve(typeof(T));
        }
    }
}
