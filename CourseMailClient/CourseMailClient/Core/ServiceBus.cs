namespace CourseMailClient.Core;

public class ServiceBus
{
    private readonly Dictionary<Type, object> services = new();

    public void Register<T>(T service) where T : class
    {
        services[typeof(T)] = service;
    }

    public T Resolve<T>() where T : class
    {
        if (services.TryGetValue(typeof(T), out var service))
            return (T)service;

        throw new InvalidOperationException($"Сервіс {typeof(T).Name} не зареєстровано");
    }
}
