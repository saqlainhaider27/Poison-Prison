using Esper.ESave.SavableObjects;
using UnityEngine.Scripting;

[Preserve]
public static class SaveAot {
    [Preserve]
    private static void Keep() {
        new SavableData<int>("", 0);
        new SavableData<bool>("", false);
        new SavableData<float>("", 0f);
        new SavableData<string>("", "");
        new SavableData<int[]>("", null);
        new SavableData<string[]>("", null);
    }
}
