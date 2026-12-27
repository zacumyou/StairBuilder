using Game;
namespace StairBuilder {
// Runtime visuals must not enter city serialization.
public partial class CurveBeforeSerializeSystem:GameSystemBase {
 protected override void OnUpdate(){World.GetExistingSystemManaged<StairSystem>()?.HideCurvesFromSave();}
}

public partial class CurveAfterSerializeSystem:GameSystemBase {
 protected override void OnUpdate(){World.GetExistingSystemManaged<StairSystem>()?.RestoreCurvesAfterSave();}
}

// Native prefab registration must precede PrefabInitializeSystem and MeshSystem.
public partial class CurvePrefabSystem:GameSystemBase {
 protected override void OnUpdate(){World.GetExistingSystemManaged<StairSystem>()?.PrepareCurvePrefabs();}
}
}
