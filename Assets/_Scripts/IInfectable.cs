using UnityEngine;

public interface IInfectable {
    Transform transform { get; }
    bool CanBeInfected { get; }
    float InfectionProgress { get; }

    void AddInfection(float amount);
}
