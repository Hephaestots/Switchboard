using System.Collections.Concurrent;

using Switchboard.Abstractions;

namespace Switchboard.Wrappers;

/// <summary>
/// One wrapper per concrete notification type, holding a handler group per notification type it reaches.
/// Non-generic: notifications have no response type, so one dictionary serves every notification type.
/// </summary>
/// <remarks>
/// With <see cref="RequestHandlerWrapperCache{TResponse}"/>, the only reflection in the library: it runs once per
/// notification type, on a cache miss.
/// </remarks>
internal static class NotificationHandlerWrapperCache
{
    private static readonly ConcurrentDictionary<Type, NotificationHandlerWrapper> Wrappers = new();

    public static NotificationHandlerWrapper Get(Type notificationType) =>
        Wrappers.GetOrAdd(notificationType, static notificationType =>
        {
            var groups = CreateHandlerGroups(notificationType);
            var wrapperType = typeof(NotificationHandlerWrapperImplementation<>).MakeGenericType(notificationType);

            // The array must be wrapped: the parameter is params object?[], and array covariance lets an array of
            // reference types convert to object?[] directly, which would pass each element as a separate constructor
            // argument (MissingMethodException). [..groups] would do the same. This overload also only finds public constructors.
            return (NotificationHandlerWrapper)Activator.CreateInstance(wrapperType, [groups])!;
        });

    /// <summary>
    /// A <c>NotificationHandlerGroup&lt;TNotification&gt;[]</c> (typed, so it matches the wrapper's constructor), one group
    /// per type from <see cref="GetNotificationTypes"/>: an exact group first, then a variant group per base type.
    /// </summary>
    private static Array CreateHandlerGroups(Type notificationType)
    {
        var notificationTypes = GetNotificationTypes(notificationType);
        var groups = Array.CreateInstance(typeof(NotificationHandlerGroup<>).MakeGenericType(notificationType), notificationTypes.Count);

        for (var i = 0; i < notificationTypes.Count; i++)
        {
            var groupType = notificationTypes[i] == notificationType
                ? typeof(ExactNotificationHandlerGroup<>).MakeGenericType(notificationType)
                : typeof(VariantNotificationHandlerGroup<,>).MakeGenericType(notificationType, notificationTypes[i]);

            groups.SetValue(Activator.CreateInstance(groupType), i);
        }

        return groups;
    }

    /// <summary>
    /// The notification types whose handlers receive a <paramref name="notificationType"/>, most-derived first:
    /// the type itself, its base classes that implement <see cref="INotification"/>, its interfaces that derive from
    /// <see cref="INotification"/> (an interface before the ones it extends), then <see cref="INotification"/> itself.
    /// </summary>
    private static List<Type> GetNotificationTypes(Type notificationType)
    {
        // Structs need no special case: the variant groups call through INotificationHandler<TBase> and pass the
        // notification as TBase (a boxing conversion for a struct), never relying on variance, which only converts
        // reference types. A struct's base type (ValueType) isn't a notification, so the loop stops after the struct.
        List<Type> notificationTypes = [];

        for (var type = notificationType; type is not null && typeof(INotification).IsAssignableFrom(type); type = type.BaseType)
            notificationTypes.Add(type);

        // GetInterfaces() has no guaranteed order, so impose one, or the order of the interface groups could vary
        // between runs. An interface inherits strictly more interfaces than any interface it extends, so sorting
        // by that count (descending) puts every interface before the ones it extends. Only that direction holds:
        // unrelated interfaces are ordered by depth too, which is fine, since they need no particular order.
        // Ties are broken by assembly-qualified name, not full name: two interfaces with the same full name from
        // different assemblies (side-by-side versions, load contexts) would otherwise keep GetInterfaces() order.
        // Ordinal, so the result doesn't depend on the machine's culture.
        notificationTypes.AddRange(notificationType.GetInterfaces()
            .Where(static type => type != typeof(INotification) && typeof(INotification).IsAssignableFrom(type))
            .OrderByDescending(static type => type.GetInterfaces().Length)
            .ThenBy(static type => type.AssemblyQualifiedName ?? type.Name, StringComparer.Ordinal));

        notificationTypes.Add(typeof(INotification));

        return notificationTypes;
    }
}
