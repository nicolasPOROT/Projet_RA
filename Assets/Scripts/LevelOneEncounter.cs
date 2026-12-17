using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.UI;
using Vuforia;

public sealed class LevelOneEncounter : MonoBehaviour
{
    private enum Step { FaceEachOther, Greeting, Approach, Battle, TimedOut, Complete }

    [Header("Marqueurs et modèles")]
    [SerializeField] private ImageTargetBehaviour pikachuTarget;
    [SerializeField] private ImageTargetBehaviour brutalibreTarget;
    [SerializeField] private LevelTwoEnergy levelTwo;
    [SerializeField] private LevelThreeReward levelThree;
    [SerializeField] private Animator pikachu;
    [SerializeField] private Animator brutalibre;
    [SerializeField] private AnimationClip pikachuIdle;
    [SerializeField] private AnimationClip brutalibreIdle;
    [SerializeField] private AnimationClip pikachuWaving;
    [SerializeField] private AnimationClip brutalibreWaving;
    [SerializeField] private AnimationClip pikachuFireball;
    [SerializeField] private AnimationClip brutalibreBoxing;

    [Header("Conditions")]
    [SerializeField, Min(0.01f)] private float approachDistance = 0.14f;
    [SerializeField, Min(0)] private float distanceTolerance = 0.02f;
    [SerializeField, Range(0, 60)] private float facingAngle = 35f;
    [SerializeField, Range(0, 15)] private float angleTolerance = 10f;
    [SerializeField, Min(0)] private float facingDuration = 0.2f;
    [SerializeField, Min(0.1f)] private float holdDuration = 2f;
    [SerializeField, Min(1)] private float approachTimeLimit = 15f;

    [Header("Interface et progression")]
    [SerializeField] private Text title;
    [SerializeField] private Text instruction;
    [SerializeField] private Text scoreDisplay;
    [SerializeField] private Text restartLabel;
    [SerializeField] private UnityEvent onLevelTwoUnlocked = new();

    public bool LevelTwoUnlocked => step == Step.Complete;
    public int Score => levelThree.Complete ? 300 : levelTwo.Delivered ? 200 : LevelTwoUnlocked ? 100 : 0;
    private float elapsedTime;
    private string finalMessage;

    private Step step;
    private PlayableGraph graph;
    private AnimationPlayableOutput pikachuOutput;
    private AnimationPlayableOutput brutalibreOutput;
    private AnimationClipPlayable pikachuWaiting;
    private AnimationClipPlayable brutalibreWaiting;
    private AnimationClipPlayable pikachuGreeting;
    private AnimationClipPlayable brutalibreGreeting;
    private AnimationClipPlayable pikachuAttack;
    private AnimationClipPlayable brutalibreAttack;
    private float facingTime;
    private float animationTime;
    private float approachTime;
    private float heldTime;
    private bool closeEnough;
    private bool facing;
    private bool readyToApproach;

    private void Awake()
    {
        graph = PlayableGraph.Create(nameof(LevelOneEncounter));
        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        pikachuOutput = AnimationPlayableOutput.Create(graph, pikachu.name, pikachu);
        brutalibreOutput = AnimationPlayableOutput.Create(graph, brutalibre.name, brutalibre);
        pikachuWaiting = AddAnimation(pikachuIdle);
        brutalibreWaiting = AddAnimation(brutalibreIdle);
        pikachuGreeting = AddAnimation(pikachuWaving);
        brutalibreGreeting = AddAnimation(brutalibreWaving);
        pikachuAttack = AddAnimation(pikachuFireball);
        brutalibreAttack = AddAnimation(brutalibreBoxing);
        graph.Play();
        Restart();
    }

    private AnimationClipPlayable AddAnimation(AnimationClip clip)
    {
        var playable = AnimationClipPlayable.Create(graph, clip);
        playable.SetSpeed(0);
        return playable;
    }

    private void StartAnimations(AnimationClipPlayable pikachuAnimation, AnimationClipPlayable brutalibreAnimation)
    {
        animationTime = 0f;
        pikachuAnimation.SetTime(0f);
        brutalibreAnimation.SetTime(0f);
        pikachuOutput.SetSourcePlayable(pikachuAnimation);
        brutalibreOutput.SetSourcePlayable(brutalibreAnimation);
        graph.Evaluate();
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

        float deltaTime = Time.unscaledDeltaTime;
        if (!levelThree.Complete)
            elapsedTime += deltaTime;
        if (step == Step.FaceEachOther || step == Step.TimedOut)
            PlayLoop(pikachuWaiting, brutalibreWaiting, deltaTime);
        if (LevelTwoUnlocked)
        {
            bool alreadyDelivered = levelTwo.Delivered;
            levelTwo.Tick();
            if (!alreadyDelivered && levelTwo.Delivered)
                levelThree.Begin();
            if (levelTwo.Delivered)
                levelThree.Tick(deltaTime);
        }
        else if (bothTracked)
            Advance(pikachuTarget.transform, brutalibreTarget.transform, deltaTime);

        UpdateDisplay(bothTracked);
    }

    private static bool AreFacing(Transform a, Transform b, Vector3 aToB, float angle)
    {
        // The printed top of a Vuforia image target points along its local +Z axis.
        Vector3 directionA = Vector3.ProjectOnPlane(aToB, a.up);
        Vector3 directionB = Vector3.ProjectOnPlane(-aToB, b.up);
        return Vector3.Dot(a.up, b.up) >= 0.85f
            && directionA.sqrMagnitude > 0.0001f && directionB.sqrMagnitude > 0.0001f
            && Vector3.Angle(a.forward, directionA) <= angle
            && Vector3.Angle(b.forward, directionB) <= angle;
    }

    private void Advance(Transform a, Transform b, float deltaTime)
    {
        Vector3 aToB = b.position - a.position;
        float distance = aToB.magnitude;
        float separationDistance = approachDistance + distanceTolerance;
        closeEnough = distance <= (closeEnough ? separationDistance : approachDistance);
        facing = AreFacing(a, b, aToB, facingAngle + (facing ? angleTolerance : 0f));

        switch (step)
        {
            case Step.FaceEachOther:
                facingTime = facing ? facingTime + deltaTime : 0f;
                if (facing && facingTime >= facingDuration)
                {
                    readyToApproach = distance > separationDistance;
                    step = Step.Greeting;
                    StartAnimations(pikachuGreeting, brutalibreGreeting);
                }
                break;

            case Step.Greeting:
                readyToApproach |= distance > separationDistance;
                PlayLoop(pikachuGreeting, brutalibreGreeting, deltaTime);
                if (animationTime >= Mathf.Max(pikachuWaving.length, brutalibreWaving.length))
                    step = Step.Approach;
                break;

            case Step.Approach:
                readyToApproach |= distance > separationDistance;
                if (readyToApproach && facing && distance <= approachDistance)
                {
                    step = Step.Battle;
                    StartAnimations(pikachuAttack, brutalibreAttack);
                }
                else
                {
                    approachTime += deltaTime;
                    if (approachTime >= approachTimeLimit)
                    {
                        step = Step.TimedOut;
                        StartAnimations(pikachuWaiting, brutalibreWaiting);
                    }
                    else
                    {
                        PlayLoop(pikachuGreeting, brutalibreGreeting, deltaTime);
                    }
                }
                break;

            case Step.Battle:
                UpdateBattle(deltaTime);
                break;
        }
    }

    private void PlayLoop(AnimationClipPlayable pikachuAnimation, AnimationClipPlayable brutalibreAnimation, float deltaTime)
    {
        animationTime += deltaTime;
        pikachuAnimation.SetTime(Mathf.Repeat(animationTime, pikachuAnimation.GetAnimationClip().length));
        brutalibreAnimation.SetTime(Mathf.Repeat(animationTime, brutalibreAnimation.GetAnimationClip().length));
        graph.Evaluate();
    }

    private void UpdateBattle(float deltaTime)
    {
        if (!facing || !closeEnough)
        {
            heldTime = 0f;
            return;
        }

        float battleDuration = Mathf.Max(pikachuFireball.length, brutalibreBoxing.length);
        animationTime = Mathf.Min(animationTime + deltaTime, battleDuration);
        heldTime += deltaTime;
        pikachuAttack.SetTime(Mathf.Min(animationTime, pikachuFireball.length));
        // The boxing clip is half as long as Fireball, so Brutalibré keeps attacking until the end.
        brutalibreAttack.SetTime(animationTime < battleDuration
            ? Mathf.Repeat(animationTime, brutalibreBoxing.length)
            : brutalibreBoxing.length);
        graph.Evaluate();

        if (animationTime >= battleDuration && heldTime >= holdDuration)
        {
            step = Step.Complete;
            levelTwo.Begin();
            onLevelTwoUnlocked.Invoke();
        }
    }

    public void Restart()
    {
        if (step == Step.TimedOut)
        {
            step = Step.Approach;
            StartAnimations(pikachuGreeting, brutalibreGreeting);
        }
        else
        {
            step = Step.FaceEachOther;
            StartAnimations(pikachuWaiting, brutalibreWaiting);
            levelTwo.ResetLevel();
            levelThree.ResetLevel();
            elapsedTime = 0f;
            finalMessage = null;
        }

        closeEnough = false;
        facing = false;
        readyToApproach = false;
        facingTime = 0f;
        approachTime = 0f;
        heldTime = 0f;
    }

    private void UpdateDisplay(bool bothTracked)
    {
        title.text = levelTwo.Delivered ? "Niveau 3 · Victoire" :
            LevelTwoUnlocked ? "Niveau 2 · Énergie" : "Niveau 1 · Duel Pokémon";
        scoreDisplay.text = Score switch { 300 => "Score  300", 200 => "Score  200", 100 => "Score  100", _ => "Score  0" };
        restartLabel.text = step == Step.TimedOut ? "Réessayer l’approche" : "Recommencer";

        if (levelThree.Complete)
        {
            finalMessage ??= $"Mission accomplie ! Temps total {Mathf.FloorToInt(elapsedTime / 60):00}:{Mathf.FloorToInt(elapsedTime % 60):00}";
            instruction.text = finalMessage;
        }
        else if (levelTwo.Delivered)
            instruction.text = levelThree.Instruction;
        else if (step == Step.Complete)
            instruction.text = levelTwo.Instruction;
        else if (step == Step.TimedOut)
            instruction.text = "Temps écoulé. Réessayez de rapprocher les cartes.";
        else if (!bothTracked)
            instruction.text = step == Step.FaceEachOther
                ? "Présentez les cartes de Pikachu et de Brutalibré."
                : "En pause. Replacez Pikachu et Brutalibré devant la caméra.";
        else
            instruction.text = step switch
            {
                Step.FaceEachOther => "Tournez le haut de chaque carte vers l’autre.",
                Step.Greeting => "Pikachu et Brutalibré se saluent.",
                Step.Approach => ApproachInstruction(),
                Step.Battle => facing && closeEnough
                    ? "Le combat commence ! Gardez les cartes proches et face à face."
                    : "Combat en pause. Rapprochez les cartes face à face.",
                _ => string.Empty
            };
    }

    private string ApproachInstruction()
    {
        int remaining = Mathf.Max(0, Mathf.CeilToInt(approachTimeLimit - approachTime));
        if (!readyToApproach)
            return $"Écartez un peu les cartes, puis rapprochez-les. ({remaining} s)";

        return $"Rapprochez les cartes face à face. ({remaining} s)";
    }
}
