using UnityEngine;
using Vuforia;

public sealed class LevelTwoEnergy : MonoBehaviour
{
    private enum Step { PlaceArena, PickUp, Carry, TimedOut, Delivered }

    [SerializeField] private ImageTargetBehaviour pikachuTarget;
    [SerializeField] private ImageTargetBehaviour brutalibreTarget;
    [SerializeField] private ImageTargetBehaviour energyTarget;
    [SerializeField] private ImageTargetBehaviour arenaTarget;
    [SerializeField] private GameObject arenaModel;
    [SerializeField] private Transform energyModel;
    [SerializeField] private Transform dropZone;

    [SerializeField, Min(0.01f)] private float hoverHeight = 0.035f;
    [SerializeField, Min(0.01f)] private float minimumCardDistance = 0.08f;
    [SerializeField, Min(0.01f)] private float arenaCenterTolerance = 0.045f;
    [SerializeField, Min(0.01f)] private float pickupCardDistance = 0.14f;
    [SerializeField, Min(1f)] private float transportTimeLimit = 30f;

    private Step step;
    private float remainingTime;
    private Quaternion energyOrientation;
    private Vector3 midpointInArena;

    private void Awake()
    {
        energyOrientation = energyModel.localRotation;
    }

    public bool Delivered => step == Step.Delivered;
    public bool TimedOut => step == Step.TimedOut;
    public int RemainingSeconds => step == Step.Carry ? Mathf.CeilToInt(remainingTime) : -1;
    public string Instruction { get; private set; }

    public void Begin()
    {
        energyTarget.gameObject.SetActive(true);
        arenaTarget.gameObject.SetActive(true);
    }

    public void ResetLevel()
    {
        step = Step.PlaceArena;
        Instruction = "Placez la carte Arène entre les deux cartes Pokémon.";
        HideArena();
        energyTarget.gameObject.SetActive(false);
        arenaTarget.gameObject.SetActive(false);
    }

    public void RetryTransport()
    {
        step = Step.PickUp;
        Instruction = "Approchez la carte Énergie de la carte Arène.";
    }

    public void Tick(float deltaTime)
    {
        bool pikachuLocated = IsTracked(pikachuTarget) || (Delivered &&
            pikachuTarget.isActiveAndEnabled && pikachuTarget.TargetStatus.Status == Status.EXTENDED_TRACKED);
        UpdateState(pikachuLocated, IsTracked(brutalibreTarget),
            IsTracked(energyTarget), IsTracked(arenaTarget), deltaTime);
    }

    private static bool IsTracked(ImageTargetBehaviour target) =>
        target.isActiveAndEnabled && target.TargetStatus.Status == Status.TRACKED;

    private void UpdateState(bool pikachuTracked, bool brutalibreTracked, bool energyTracked,
        bool arenaTracked, float deltaTime)
    {
        Transform arena = arenaTarget.transform;
        Transform pikachu = pikachuTarget.transform;
        if (step == Step.PlaceArena)
        {
            if (!arenaTracked || !pikachuTracked || !brutalibreTracked || !ArenaIsCentered(arena))
            {
                HideArena();
                Instruction = "Placez la carte Arène entre les deux cartes Pokémon.";
                return;
            }
            step = Step.PickUp;
        }

        arenaModel.SetActive(arenaTracked);
        if (TimedOut)
            return;

        if (step == Step.PickUp)
        {
            if (arenaTracked && pikachuTracked && brutalibreTracked)
            {
                Vector3 midpoint = (pikachu.position + brutalibreTarget.transform.position) * 0.5f;
                midpointInArena = arena.InverseTransformPoint(midpoint);
            }
            if (arenaTracked)
                ShowEnergy(arena.TransformPoint(midpointInArena) + arena.up * hoverHeight, arena.rotation);
            else
                energyModel.gameObject.SetActive(false);

            if (!arenaTracked || !energyTracked ||
                (energyTarget.transform.position - arena.position).sqrMagnitude > pickupCardDistance * pickupCardDistance)
            {
                Instruction = "Approchez la carte Énergie de la carte Arène.";
                return;
            }

            step = Step.Carry;
            remainingTime = transportTimeLimit;
            ShowEnergy(EnergyGripPosition(), energyTarget.transform.rotation);
            dropZone.gameObject.SetActive(pikachuTracked);
            Instruction = "Posez l’énergie près de Pikachu.";
            return;
        }

        dropZone.gameObject.SetActive(step == Step.Carry && pikachuTracked);

        Vector3 depositedPosition = dropZone.position + dropZone.up * hoverHeight;
        if (Delivered)
        {
            if (pikachuTracked)
                ShowEnergy(depositedPosition, dropZone.rotation);
            else
                energyModel.gameObject.SetActive(false);
            Instruction = "Énergie déposée !";
            return;
        }

        if (energyTracked)
            ShowEnergy(EnergyGripPosition(), energyTarget.transform.rotation);
        else
            energyModel.gameObject.SetActive(false);

        if (!energyTracked || !pikachuTracked)
        {
            Instruction = "Pause. Montrez Énergie et Pikachu.";
            return;
        }

        // The unit cube's local X/Z bounds match the visible rectangle.
        Vector3 cardCenter = dropZone.InverseTransformPoint(energyTarget.transform.position);
        float height = Vector3.Dot(energyTarget.transform.position - dropZone.position, dropZone.up);
        if (Mathf.Abs(cardCenter.x) <= 0.5f && Mathf.Abs(cardCenter.z) <= 0.5f && Mathf.Abs(height) <= 0.5f)
        {
            step = Step.Delivered;
            dropZone.gameObject.SetActive(false);
            ShowEnergy(depositedPosition, dropZone.rotation);
            energyTarget.gameObject.SetActive(false);
            Instruction = "Énergie déposée !";
            return;
        }

        remainingTime = Mathf.Max(0f, remainingTime - deltaTime);
        if (remainingTime <= 0f)
        {
            step = Step.TimedOut;
            dropZone.gameObject.SetActive(false);
            energyModel.gameObject.SetActive(false);
            Instruction = "Temps écoulé. Réessayez le transport.";
            return;
        }

        Instruction = "Posez l’énergie près de Pikachu.";
    }
    private bool ArenaIsCentered(Transform arena)
    {
        Vector3 toPikachu = pikachuTarget.transform.position - arena.position;
        Vector3 toBrutalibre = brutalibreTarget.transform.position - arena.position;
        Vector3 between = Vector3.ProjectOnPlane(toBrutalibre - toPikachu, arena.up);
        Vector3 midpoint = (toPikachu + toBrutalibre) * 0.5f;
        return between.sqrMagnitude >= minimumCardDistance * minimumCardDistance
            && midpoint.sqrMagnitude <= arenaCenterTolerance * arenaCenterTolerance
            && Mathf.Abs(Vector3.Dot(midpoint, between)) < between.sqrMagnitude * 0.5f;
    }

    private Vector3 EnergyGripPosition() =>
        energyTarget.transform.position + energyTarget.transform.up * hoverHeight;

    private void HideArena()
    {
        arenaModel.SetActive(false);
        dropZone.gameObject.SetActive(false);
        energyModel.gameObject.SetActive(false);
    }

    private void ShowEnergy(Vector3 position, Quaternion rotation)
    {
        energyModel.SetPositionAndRotation(position, rotation * energyOrientation);
        energyModel.gameObject.SetActive(true);
    }
}
