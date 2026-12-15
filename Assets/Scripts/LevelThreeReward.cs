using UnityEngine;
using Vuforia;

public sealed class LevelThreeReward : MonoBehaviour
{
    private enum Phase { Locked, Waiting, Dance, Audio, Complete }

    [SerializeField] private ImageTargetBehaviour rewardTarget;
    [SerializeField] private Transform avatar;
    [SerializeField] private AudioSource victoryAudio;
    [SerializeField] private ParticleSystem confetti;
    [SerializeField, Min(1f)] private float danceDuration = 4f;

    private Phase phase;
    private Vector3 restPosition;
    private Quaternion restRotation;
    private float animationTime;
    private bool paused;

    public bool Complete => phase == Phase.Complete;
    public string Instruction { get; private set; }

    public void ResetLevel()
    {
        victoryAudio.Stop();
        confetti.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (phase != Phase.Locked)
            avatar.SetLocalPositionAndRotation(restPosition, restRotation);
        avatar.gameObject.SetActive(false);
        rewardTarget.gameObject.SetActive(false);
        phase = Phase.Locked;
        paused = false;
        animationTime = 0f;
    }

    public void Begin()
    {
        restPosition = avatar.localPosition;
        restRotation = avatar.localRotation;
        phase = Phase.Waiting;
        Instruction = "Énergie déposée ! Présentez la carte E (Absol).";
        rewardTarget.gameObject.SetActive(true);
    }

    public void Tick(float deltaTime)
    {
        UpdateReward(rewardTarget.TargetStatus.Status == Status.TRACKED, deltaTime);
    }

    private void UpdateReward(bool tracked, float deltaTime)
    {
        if (phase == Phase.Locked)
            return;

        avatar.gameObject.SetActive(tracked);
        if (!tracked)
        {
            if (phase == Phase.Waiting)
                return;
            if (!paused && phase == Phase.Audio)
                victoryAudio.Pause();
            if (!paused && confetti.isPlaying)
                confetti.Pause();
            paused = true;
            if (!Complete)
                Instruction = "En pause. Replacez la carte E devant la caméra.";
            return;
        }

        if (paused)
        {
            if (phase == Phase.Audio)
                victoryAudio.UnPause();
            if (confetti.isPaused)
                confetti.Play();
            paused = false;
        }

        if (phase == Phase.Waiting)
            phase = Phase.Dance;

        animationTime += deltaTime;
        if (phase == Phase.Dance)
        {
            Instruction = "Danse de victoire ! Gardez la carte E visible.";
            float progress = Mathf.Clamp01(animationTime / danceDuration);
            float beat = progress * 8f * Mathf.PI;
            float bounce = Mathf.Abs(Mathf.Sin(beat));
            Vector3 offset = new Vector3(0.012f * Mathf.Sin(beat), 0.016f * bounce, 0f);
            float spin = 720f * Mathf.SmoothStep(0f, 1f, progress);
            Quaternion turn = Quaternion.Euler(0f, spin, 12f * Mathf.Sin(beat));
            avatar.SetLocalPositionAndRotation(restPosition + offset, turn * restRotation);
            if (progress < 1f)
                return;

            phase = Phase.Audio;
            animationTime = 0f;
            victoryAudio.Play();
        }

        // A quieter sway replaces the jumps while the victory clip plays.
        float sway = Mathf.Sin(animationTime * 3f);
        avatar.SetLocalPositionAndRotation(restPosition, Quaternion.Euler(0f, 8f * sway, 0f) * restRotation);
        if (phase == Phase.Audio)
        {
            Instruction = "Bravo ! Gardez la carte E visible.";
            if (victoryAudio.isPlaying || animationTime == 0f)
                return;

            phase = Phase.Complete;
            confetti.Play();
        }
    }
}
