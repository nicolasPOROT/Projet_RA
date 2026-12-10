using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.UI;
using Vuforia;

public sealed class LevelOneEncounter : MonoBehaviour
{
    private enum Step { Approach, Encounter, Align, Rotate, TimedOut, Complete }

    [Header("Marqueurs et modèles")]
    [SerializeField] private ImageTargetBehaviour pikachuTarget;
    [SerializeField] private ImageTargetBehaviour brutalibreTarget;
    [SerializeField] private ImageTargetBehaviour absolTarget;
    [SerializeField] private Animator pikachu;
    [SerializeField] private Animator brutalibre;
    [SerializeField] private AnimationClip pikachuClip;
    [SerializeField] private AnimationClip brutalibreClip;

    [Header("Conditions")]
    [SerializeField, Min(0.01f)] private float approachDistance = 0.12f;
    [SerializeField, Min(0)] private float distanceTolerance = 0.02f;
    [SerializeField, Range(0, 40)] private float alignmentAngle = 25f;
    [SerializeField, Range(45, 180)] private float rotationAngle = 55f;
    [SerializeField, Range(0, 15)] private float angleTolerance = 10f;
    [SerializeField, Min(0.1f)] private float holdDuration = 2f;
    [SerializeField, Min(1)] private float rotationTimeLimit = 15f;
    [SerializeField, Range(0.1f, 0.9f)] private float pikachuScale = 0.5f;

    [Header("Interface et progression")]
    [SerializeField] private Text title;
    [SerializeField] private Text instruction;
    [SerializeField] private Text scoreDisplay;
    [SerializeField] private Text restartLabel;
    [SerializeField] private UnityEvent onLevelTwoUnlocked = new();

    public bool LevelTwoUnlocked => step == Step.Complete;
    public int Score => LevelTwoUnlocked ? 100 : 0;

    private Step step;
    private PlayableGraph graph;
    private AnimationClipPlayable pikachuAnimation;
    private AnimationClipPlayable brutalibreAnimation;
    private Vector3 originalScale;
    private float encounterTime;
    private float rotationTime;
    private float heldTime;
    private bool closeEnough;
    private bool rotatedEnough;

    private void Awake()
    {
        originalScale = pikachu.transform.localScale;
        graph = PlayableGraph.Create(nameof(LevelOneEncounter));
        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        pikachuAnimation = AddAnimation(pikachu, pikachuClip);
        brutalibreAnimation = AddAnimation(brutalibre, brutalibreClip);
        graph.Play();
        Restart();
    }

    private AnimationClipPlayable AddAnimation(Animator animator, AnimationClip clip)
    {
        var playable = AnimationClipPlayable.Create(graph, clip);
        playable.SetSpeed(0);
        AnimationPlayableOutput.Create(graph, animator.name, animator).SetSourcePlayable(playable);
        return playable;
    }

    private void OnDestroy()
    {
        if (graph.IsValid())
            graph.Destroy();
    }

    private void LateUpdate()
    {
        bool bothTracked = pikachuTarget.TargetStatus.Status == Status.TRACKED
            && brutalibreTarget.TargetStatus.Status == Status.TRACKED;

        if (bothTracked)
        {
            Transform a = pikachuTarget.transform;
            Transform b = brutalibreTarget.transform;
            // Image targets lie in their local XZ plane. Compare their headings on Pikachu's card.
            Vector3 heading = Vector3.ProjectOnPlane(b.forward, a.up);
            float angle = heading.sqrMagnitude > 0.001f ? Vector3.Angle(a.forward, heading) : 0f;
            Advance(Vector3.Distance(a.position, b.position), angle, Time.unscaledDeltaTime);
        }

        UpdateDisplay(bothTracked);
    }

    private void Advance(float distance, float angle, float deltaTime)
    {
        closeEnough = distance <= approachDistance + (closeEnough ? distanceTolerance : 0f);

        switch (step)
        {
            case Step.Approach:
                if (closeEnough)
                    step = Step.Encounter;
                break;

            case Step.Encounter:
                encounterTime += deltaTime;
                SampleEncounter(encounterTime);
                if (encounterTime >= Mathf.Max(pikachuClip.length, brutalibreClip.length))
                    step = Step.Align;
                break;

            case Step.Align:
                if (closeEnough && angle <= alignmentAngle)
                    step = Step.Rotate;
                break;

            case Step.Rotate:
                UpdateRotation(angle, deltaTime);
                break;
        }
    }

    private void SampleEncounter(float seconds)
    {
        pikachuAnimation.SetTime(Mathf.Min(seconds, pikachuClip.length));
        brutalibreAnimation.SetTime(Mathf.Min(seconds, brutalibreClip.length));
        graph.Evaluate();
    }

    private void UpdateRotation(float angle, float deltaTime)
    {
        float threshold = rotationAngle - (rotatedEnough ? angleTolerance : 0f);
        rotatedEnough = closeEnough && angle >= threshold;
        pikachu.transform.localScale = originalScale * (rotatedEnough ? pikachuScale : 1f);
        heldTime = rotatedEnough ? heldTime + deltaTime : 0f;
        rotationTime += deltaTime;

        if (heldTime >= holdDuration)
        {
            step = Step.Complete;
            SetAbsolUnlocked(true);
            onLevelTwoUnlocked.Invoke();
        }
        else if (rotationTime >= rotationTimeLimit)
        {
            step = Step.TimedOut;
            pikachu.transform.localScale = originalScale;
        }
    }

    public void Restart()
    {
        if (step == Step.TimedOut)
        {
            step = Step.Align;
        }
        else
        {
            step = Step.Approach;
            encounterTime = 0f;
            SampleEncounter(0f);
            SetAbsolUnlocked(false);
        }

        closeEnough = false;
        rotatedEnough = false;
        rotationTime = 0f;
        heldTime = 0f;
        pikachu.transform.localScale = originalScale;
    }

    private void SetAbsolUnlocked(bool unlocked)
    {
        absolTarget.gameObject.SetActive(unlocked);
    }

    private void UpdateDisplay(bool bothTracked)
    {
        title.text = LevelTwoUnlocked ? "Niveau 2 débloqué" : "Niveau 1";
        scoreDisplay.text = LevelTwoUnlocked ? "Score  100" : "Score  0";
        restartLabel.text = step == Step.TimedOut ? "Réessayer la rotation" : "Recommencer";

        if (step == Step.Complete)
            instruction.text = "Niveau 1 réussi ! Présentez la carte d’Absol.";
        else if (step == Step.TimedOut)
            instruction.text = "Temps écoulé. Réessayez la rotation.";
        else if (!bothTracked)
            instruction.text = step == Step.Approach
                ? "Présentez les cartes de Pikachu et de Brutalibré."
                : "En pause. Replacez Pikachu et Brutalibré devant la caméra.";
        else
            instruction.text = step switch
            {
                Step.Approach => "Rapprochez les deux cartes.",
                Step.Encounter => "Pikachu et Brutalibré se combattent.",
                Step.Align => "Gardez les cartes proches et orientez-les dans le même sens.",
                Step.Rotate => RotationInstruction(),
                _ => string.Empty
            };
    }

    private string RotationInstruction()
    {
        int remaining = Mathf.Max(0, Mathf.CeilToInt(rotationTimeLimit - rotationTime));
        if (rotatedEnough)
            return $"Gardez cette position ({heldTime:0.0}/{holdDuration:0.#} s) · {remaining} s restantes";

        return closeEnough
            ? $"Tournez une carte d’au moins {rotationAngle:0}° sur la table · {remaining} s restantes"
            : $"Rapprochez les deux cartes · {remaining} s restantes";
    }
}
