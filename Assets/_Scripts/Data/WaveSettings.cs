using UnityEngine;

[CreateAssetMenu(fileName = "Wave Settings", menuName = "Poison Prison/Settings/Waves")]
public class WaveSettings : ScriptableObject {
    [Min(1), Tooltip("Surviving this wave wins the run")] public int LastWave = 20;
    [Min(0f)] public float CountdownSeconds = 3f;

    [Header("Length in seconds")]
    [Min(1f)] public float BaseDuration = 45f;
    [Min(0f)] public float DurationPerWave = 5f;
    [Min(1f)] public float MaxDuration = 90f;

    [Header("Villagers")]
    [Min(1)] public int BaseVillagers = 16;
    [Min(0)] public int VillagersPerWave = 2;
    [Min(1)] public int MaxVillagers = 38;
    [Min(0f), Tooltip("Metres kept free around the player")] public float SpawnDistanceFromPlayer = 8f;
    [Range(5f, 100f), Tooltip("The wave is lost when more than this percent of the village is infected")] public float OutbreakPercent = 50f;

    [Header("Patient zeros")]
    [Min(0f), Tooltip("Seconds before they appear")] public float PatientZeroDelay = 2.5f;
    [Min(1), Tooltip("One more appears every this many waves")] public int WavesPerExtraPatientZero = 4;
    [Min(1)] public int MaxPatientZeros = 5;

    [Header("Difficulty")]
    [Tooltip("Percent faster each wave")] public float SpeedPerWave = 5f;
    [Tooltip("Most percent faster")] public float MaxSpeedBonus = 50f;
    [Tooltip("Percent more resistance each wave")] public float ResistancePerWave = 9f;
    [Min(0f), Tooltip("How fast infection spreads on wave 1; 1 is full speed")] public float BaseInfection = 0.52f;
    [Tooltip("Percent faster infection each wave")] public float InfectionPerWave = 4.5f;
    [Min(0f), Tooltip("Metres of extra sight each wave")] public float SightPerWave = 1f;
    [Min(0f)] public float MaxExtraSight = 10f;

    [Header("Hearing")]
    [Min(1), Tooltip("Infected hear the player from this wave on")] public int HearingFromWave = 3;
    [Min(0f), Tooltip("Metres")] public float BaseHearing = 4f;
    [Min(0f)] public float HearingPerWave = 1f;
    [Min(0f)] public float MaxHearing = 9f;

    public int VillagerCount(int wave) => Mathf.Min(BaseVillagers + VillagersPerWave * (wave - 1), MaxVillagers);
    public int PatientZeroCount(int wave) => Mathf.Min(1 + (wave - 1) / Mathf.Max(1, WavesPerExtraPatientZero), MaxPatientZeros);
    public float Duration(int wave) => Mathf.Min(BaseDuration + DurationPerWave * (wave - 1), MaxDuration);
    public float Speed(int wave) => 1f + Mathf.Min(SpeedPerWave * (wave - 1), MaxSpeedBonus) / 100f;
    public float Resistance(int wave) => 1f + ResistancePerWave / 100f * (wave - 1);
    public float Infection(int wave) => BaseInfection * (1f + InfectionPerWave / 100f * (wave - 1));
    public float ExtraSight(int wave) => Mathf.Min(SightPerWave * (wave - 1), MaxExtraSight);
    public float Hearing(int wave) => wave >= HearingFromWave ? Mathf.Min(BaseHearing + HearingPerWave * (wave - HearingFromWave), MaxHearing) : 0f;
}
