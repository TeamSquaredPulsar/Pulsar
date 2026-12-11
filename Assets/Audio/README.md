# Audio

The audio for Pulsar is powered by FMOD, and within this namespace is a series of helper classes to handle connecting Pulsar Monobehaviors to their desired FMOD events and audio.

[AudioManager](Definitions/AudioManager.cs) is where all classes should go through if they want to generate any sort of sound in the game, with [FmodEvents](Definitions/FmodEvents.cs) containing references to all of the types of audio that can be created.
