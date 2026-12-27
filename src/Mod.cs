using Game;
using Game.Modding;
using Game.SceneFlow;
using Unity.Entities;
namespace StairBuilder {
public sealed class Mod:IMod {
 internal static readonly Colossal.Logging.ILog Log=Colossal.Logging.LogManager.GetLogger("StairBuilder").SetShowsErrorsInUI(false);
 internal static Settings Options;
 public void OnLoad(UpdateSystem update){
  // Avoid reopening the log for every message during asset streaming.
  Log.keepStreamOpen=true;
  Options=new Settings(this);Colossal.IO.AssetDatabase.AssetDatabase.global.LoadSettings("StairBuilder",Options,new Settings(this));Options.RegisterKeyBindings();Options.RegisterInOptionsUI();
  Locale.Register();
  update.UpdateBefore<CurvePrefabSystem,Game.Prefabs.PrefabInitializeSystem>(SystemUpdatePhase.PrefabUpdate);
  update.UpdateBefore<CurveBeforeSerializeSystem,Game.Serialization.SerializerSystem>(SystemUpdatePhase.Serialize);
  update.UpdateAfter<CurveAfterSerializeSystem,Game.Serialization.SerializerSystem>(SystemUpdatePhase.Serialize);
  update.UpdateAt<StairSystem>(SystemUpdatePhase.ToolUpdate);update.UpdateAt<StairTool>(SystemUpdatePhase.ToolUpdate);update.UpdateAt<StairUI>(SystemUpdatePhase.UIUpdate);
  World.DefaultGameObjectInjectionWorld.GetOrCreateSystemManaged<Game.Serialization.SerializerSystem>().SetDirty();
  BulldozerBridge.Install(this);SurfaceBridge.Install(this);
  Log.Info("Stair Builder "+typeof(Mod).Assembly.GetName().Version+" loaded");
 }
 public void OnDispose(){
  MoveItBridge.Dispose();SurfaceBridge.Dispose();BulldozerBridge.Dispose();
  var w=World.DefaultGameObjectInjectionWorld;if(w!=null&&w.IsCreated)w.GetExistingSystemManaged<StairSystem>()?.Shutdown();
  Options?.UnregisterInOptionsUI();Locale.Unregister();
 }
}
}
