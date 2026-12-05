using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Video;

/// <summary>
/// Ставит на паузу и продолжает всё движение сцены с того же места:
/// Animator, устаревший Animation, ParticleSystem, Timeline (PlayableDirector),
/// видео (VideoPlayer) и звук (AudioSource).
/// Скорости и состояния запоминаются, поэтому после Resume всё идёт дальше,
/// а не начинается заново.
/// </summary>
public static class SceneAnimationPause
{
    private struct LegacyAnimationState
    {
        public AnimationState state;
        public float speed;
    }

    private static readonly Dictionary<Animator, float> animatorSpeeds = new Dictionary<Animator, float>();
    private static readonly List<LegacyAnimationState> legacyStates = new List<LegacyAnimationState>();
    private static readonly List<ParticleSystem> pausedParticles = new List<ParticleSystem>();
    private static readonly List<PlayableDirector> pausedDirectors = new List<PlayableDirector>();
    private static readonly List<VideoPlayer> pausedVideos = new List<VideoPlayer>();
    private static readonly List<AudioSource> pausedAudioSources = new List<AudioSource>();

    public static bool IsPaused { get; private set; }

    /// <summary>
    /// Поставить на паузу все анимации сцены.
    /// excludeRoot — иерархия, которую не трогаем (например, само меню).
    /// </summary>
    public static void Pause(Transform excludeRoot = null)
    {
        if (IsPaused)
            return;

        IsPaused = true;

        animatorSpeeds.Clear();
        Animator[] animators = Object.FindObjectsOfType<Animator>(true);
        for (int i = 0; i < animators.Length; i++)
        {
            Animator animator = animators[i];
            if (IsInside(animator.transform, excludeRoot))
                continue;

            animatorSpeeds[animator] = animator.speed;
            animator.speed = 0f;
        }

        legacyStates.Clear();
        Animation[] legacyAnimations = Object.FindObjectsOfType<Animation>(true);
        for (int i = 0; i < legacyAnimations.Length; i++)
        {
            if (IsInside(legacyAnimations[i].transform, excludeRoot))
                continue;

            foreach (AnimationState state in legacyAnimations[i])
            {
                legacyStates.Add(new LegacyAnimationState { state = state, speed = state.speed });
                state.speed = 0f;
            }
        }

        pausedParticles.Clear();
        ParticleSystem[] particles = Object.FindObjectsOfType<ParticleSystem>(true);
        for (int i = 0; i < particles.Length; i++)
        {
            ParticleSystem particle = particles[i];
            if (!particle.isPlaying || particle.isPaused || IsInside(particle.transform, excludeRoot))
                continue;

            pausedParticles.Add(particle);
            particle.Pause(true);
        }

        pausedDirectors.Clear();
        PlayableDirector[] directors = Object.FindObjectsOfType<PlayableDirector>(true);
        for (int i = 0; i < directors.Length; i++)
        {
            PlayableDirector director = directors[i];
            if (director.state != PlayState.Playing || IsInside(director.transform, excludeRoot))
                continue;

            pausedDirectors.Add(director);
            director.Pause();
        }

        // Видео сначала, чтобы его звуковые дорожки не попали в список AudioSource.
        pausedVideos.Clear();
        VideoPlayer[] videos = Object.FindObjectsOfType<VideoPlayer>(true);
        for (int i = 0; i < videos.Length; i++)
        {
            VideoPlayer video = videos[i];
            if (!video.isPlaying || IsInside(video.transform, excludeRoot))
                continue;

            pausedVideos.Add(video);
            video.Pause();
        }

        pausedAudioSources.Clear();
        AudioSource[] audioSources = Object.FindObjectsOfType<AudioSource>(true);
        for (int i = 0; i < audioSources.Length; i++)
        {
            AudioSource audioSource = audioSources[i];
            if (!audioSource.isPlaying || IsInside(audioSource.transform, excludeRoot))
                continue;

            pausedAudioSources.Add(audioSource);
            audioSource.Pause();
        }
    }

    /// <summary>Продолжить все анимации сцены с момента паузы.</summary>
    public static void Resume()
    {
        if (!IsPaused)
            return;

        IsPaused = false;

        foreach (KeyValuePair<Animator, float> pair in animatorSpeeds)
        {
            if (pair.Key != null)
                pair.Key.speed = pair.Value;
        }
        animatorSpeeds.Clear();

        for (int i = 0; i < legacyStates.Count; i++)
        {
            LegacyAnimationState item = legacyStates[i];
            if (item.state != null)
                item.state.speed = item.speed;
        }
        legacyStates.Clear();

        for (int i = 0; i < pausedParticles.Count; i++)
        {
            if (pausedParticles[i] != null)
                pausedParticles[i].Play(true);
        }
        pausedParticles.Clear();

        for (int i = 0; i < pausedDirectors.Count; i++)
        {
            if (pausedDirectors[i] != null)
                pausedDirectors[i].Resume();
        }
        pausedDirectors.Clear();

        for (int i = 0; i < pausedVideos.Count; i++)
        {
            if (pausedVideos[i] != null)
                pausedVideos[i].Play();
        }
        pausedVideos.Clear();

        for (int i = 0; i < pausedAudioSources.Count; i++)
        {
            if (pausedAudioSources[i] != null)
                pausedAudioSources[i].UnPause();
        }
        pausedAudioSources.Clear();
    }

    private static bool IsInside(Transform target, Transform root)
    {
        return root != null && target != null && (target == root || target.IsChildOf(root));
    }
}
