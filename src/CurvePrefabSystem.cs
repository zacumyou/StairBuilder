using Game;
namespace StairBuilder {
// Runtime visuals must not enter city serialization; they are recreated on the next tool update.
public partial class CurveBeforeSerializeSystem:GameSystemBase {
 protected override void OnUpdate(){World.GetExistingSystemManaged<StairSystem>()?.BeforeSerializeCurves();}
}

// Native prefab registration must precede PrefabInitializeSystem and MeshSystem.
public partial class CurvePrefabSystem:GameSystemBase {
 protected override void OnUpdate(){World.GetExistingSystemManaged<StairSystem>()?.PrepareCurvePrefabs();}
}
}
