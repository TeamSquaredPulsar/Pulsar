using System;
using System.Collections.Generic;
using FMODUnity;
using FMOD.Studio;
using UnityEngine;
using STOP_MODE = FMOD.Studio.STOP_MODE;

namespace Pulsar.Audio
{
/// <summary>
/// Static class for handling creating and holding references to all of the
/// FMOD types.
/// This creates a single place where all audio is created from, which makes
/// it easier to debug and track for memory purposes.
/// Also handles processing all of the event arguments.
/// See <see cref="FmodEvents"/> and <see cref="FmodEventParameterNames"/> for
/// the various sounds and arguments that can be used.
/// </summary>
public static class AudioManager
{
    public static FmodEvents FmodEvents;

    // ReSharper disable once CollectionNeverQueried.Local
    private static readonly List<EventInstance> s_EventInstances = new();

    // ReSharper disable once CollectionNeverQueried.Local
    private static readonly List<StudioEventEmitter> s_EventEmitters = new();

    private static EventInstance s_musicEventInstance;

    public static void PlayOneShot(EventReference sound, Vector3 worldPos)
    {
        RuntimeManager.PlayOneShot(sound, worldPos);
    }

    public static void StartBGM()
    {
        if (s_musicEventInstance.isValid())
        {
            s_musicEventInstance.stop(STOP_MODE.ALLOWFADEOUT);
            s_musicEventInstance.release();
        }

        s_musicEventInstance = CreateInstance(FmodEvents.Instance.BGM);
        s_musicEventInstance.start();
    }

    public static void SetVolume(VolumeChannel channel, float volume)
    {
        string channelName = channel switch
        {
            VolumeChannel.Master => FmodEventParameterNames.MasterVolumeName,
            VolumeChannel.Music  => FmodEventParameterNames.MusicVolumeName,
            VolumeChannel.Sfx    => FmodEventParameterNames.SfxVolumeName,
            _ => throw new ArgumentOutOfRangeException(nameof(channel), channel,
                null),
        };
        RuntimeManager.StudioSystem.setParameterByName(channelName, volume);
    }

    public static EventInstance CreateInstance(EventReference eventReference)
    {
        EventInstance eventInstance
            = RuntimeManager.CreateInstance(eventReference);
        s_EventInstances.Add(eventInstance);
        return eventInstance;
    }

    public static StudioEventEmitter CreateEmitter(
        EventReference eventReference,
        GameObject emitterObject)
    {
        StudioEventEmitter emitter
            = emitterObject.GetComponent<StudioEventEmitter>();
        if (emitter == null)
        {
            throw new ArgumentException(
                $"{emitterObject.name} does not have an emitter");
        }

        emitter.EventReference = eventReference;
        s_EventEmitters.Add(emitter);
        return emitter;
    }
}
}
