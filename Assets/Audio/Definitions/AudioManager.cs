using System;
using System.Collections.Generic;
using FMODUnity;
using FMOD.Studio;
using UnityEngine;
using STOP_MODE = FMOD.Studio.STOP_MODE;
namespace Pulsar.Audio
{
public static class AudioManager
{
    private static readonly List<EventInstance> _eventInstances = new();

    private static readonly List<StudioEventEmitter> _eventEmitters = new();

    private static EventInstance _musicEventInstance;

    public static void PlayOneShot(EventReference sound, Vector3 worldPos)
    {
        RuntimeManager.PlayOneShot(sound, worldPos);
    }

    public static void StartBGM()
    {
        if (_musicEventInstance.isValid())
        {
            _musicEventInstance.stop(STOP_MODE.ALLOWFADEOUT);
            _musicEventInstance.release();
        }

        _musicEventInstance = CreateInstance(FmodEvents.Instance.BGM);
        _musicEventInstance.start();
    }

    public static EventInstance CreateInstance(EventReference eventReference)
    {
        EventInstance eventInstance
            = RuntimeManager.CreateInstance(eventReference);
        _eventInstances.Add(eventInstance);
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
        _eventEmitters.Add(emitter);
        return emitter;
    }
}
}
