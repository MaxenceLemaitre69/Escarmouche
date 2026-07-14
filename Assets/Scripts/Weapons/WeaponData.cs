// ============================================================
//  WeaponData.cs
//  Projet      : Unity Escarmouche
//  Description : ScriptableObject — stats d'une arme
//  Créer via clic droit > Create > Escarmouche > WeaponData
// ============================================================

using UnityEngine;

[CreateAssetMenu(fileName = "NewWeapon", menuName = "Escarmouche/WeaponData")]
public class WeaponData : ScriptableObject
{
    [Header("Identité")]
    public string weaponName  = "Arme";
    public bool   isAutomatic = true;

    [Header("Stats de base")]
    public int   damage       = 20;
    public float range        = 100f;
    public float fireRate     = 0.1f;
    public int   magazineSize = 30;
    public float reloadTime   = 2f;

    [Header("Recul caméra (Nerve)")]
    public float recoilVertical   = 2f;
    public float recoilHorizontal = 0.5f;
    public float recoilRecovery   = 8f;

    [Header("Recul caméra (Steady)")]
    public float recoilVertical_Steady   = 0.8f;
    public float recoilHorizontal_Steady = 0.1f;
    public float recoilRecovery_Steady   = 12f;

    [Header("Dispersion raycast (Nerve)")]
    public float spreadNerve  = 0.03f;

    [Header("Dispersion raycast (Steady)")]
    public float spreadSteady = 0.005f;

    [Header("Dispersion selon l'état (multiplicateurs)")]
    [Tooltip("Multiplicateur spread quand le joueur marche")]
    public float spreadWalkMultiplier   = 1.5f;
    [Tooltip("Multiplicateur spread quand le joueur sprinte")]
    public float spreadSprintMultiplier = 2.5f;
    [Tooltip("Multiplicateur spread quand le joueur est en l'air")]
    public float spreadAirMultiplier    = 3f;

    [Header("Recul visuel arme (kick)")]
    public float kickAmount   = 0.05f;
    public float kickRecovery = 10f;
}