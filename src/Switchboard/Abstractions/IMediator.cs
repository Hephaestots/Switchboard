namespace Switchboard.Abstractions;

/// <summary>
/// Provides an abstraction for sending requests and publishing notifications.
/// </summary>
public interface IMediator : ISender, IPublisher { }
