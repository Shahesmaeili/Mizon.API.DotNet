# Track voice renditions

MusicVoiceVariantsOperation exposes server-prepared alternate vocals and mixes
through a generated JSON contract and the existing MusicContent cache domain.
The client cache uses an eight-second cap and the server deadline. The response
carries public rendition, model, artist and media IDs. The client does not
execute a voice model. Windows uses the returned IDs through its existing media
cache and playback mixer.
