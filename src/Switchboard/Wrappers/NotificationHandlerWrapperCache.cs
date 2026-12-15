using System.Collections.Concurrent;

namespace Switchboard.Wrappers;

internal static class NotificationHandlerWrapperCache
{
    private static readonly ConcurrentDictionary<Type, NotificationHandlerWrapper> Wrappers = new();

    public static NotificationHandlerWrapper Get(Type notificationType) =>
        Wrappers.GetOrAdd(notificationType, static notificationType =>
        {
            var wrapperType = typeof(NotificationHandlerWrapperImplementation<>).MakeGenericType(notificationType);
            return (NotificationHandlerWrapper)Activator.CreateInstance(wrapperType)!;
        });
}
