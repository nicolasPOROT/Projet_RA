using System;
using UnityEngine;
using Vuforia;

public sealed class PokedexScanner : MonoBehaviour
{
    [Serializable]
    private struct Entry
    {
        public ImageTargetBehaviour target;
        public GameObject plane;
    }

    [SerializeField] private ImageTargetBehaviour scannerTarget;
    [SerializeField] private Entry[] entries;

    private void LateUpdate() => ShowOnly(FindNearestPlane());

    private void OnDisable() => ShowOnly(null);

    private void ShowOnly(GameObject visiblePlane)
    {
        foreach (Entry entry in entries)
        {
            bool visible = entry.plane == visiblePlane;
            if (entry.plane != null && entry.plane.activeSelf != visible)
                entry.plane.SetActive(visible);
        }
    }

    private GameObject FindNearestPlane()
    {
        if (!IsTracked(scannerTarget))
            return null;

        Vector3 scannerPosition = scannerTarget.transform.position;
        float nearestDistance = float.PositiveInfinity;
        GameObject nearestPlane = null;
        foreach (Entry entry in entries)
        {
            if (entry.plane == null || !IsTracked(entry.target))
                continue;

            float distance = (entry.target.transform.position - scannerPosition).sqrMagnitude;
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestPlane = entry.plane;
            }
        }

        return nearestPlane;
    }

    private static bool IsTracked(ImageTargetBehaviour target) =>
        target != null && target.isActiveAndEnabled && target.TargetStatus.Status == Status.TRACKED;
}
