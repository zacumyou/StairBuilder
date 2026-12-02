using Colossal.IO.AssetDatabase;
using Game.Input;
using Game.Modding;
using Game.Settings;
using Game.UI.Widgets;
namespace StairBuilder {
[FileLocation("StairBuilder")]
[SettingsUIKeyboardAction("Confirm",ActionType.Button,usages:new[]{"StairBuilder.Tool"})]
[SettingsUIKeyboardAction("Cancel",ActionType.Button,usages:new[]{"StairBuilder.Tool"})]
[SettingsUIKeyboardAction("Raise",ActionType.Button,usages:new[]{"StairBuilder.Tool"})]
[SettingsUIKeyboardAction("Lower",ActionType.Button,usages:new[]{"StairBuilder.Tool"})]
public sealed class Settings:ModSetting {
 public Settings(IMod mod):base(mod){}
 [SettingsUIHidden] public string PanelPosition{get;set;}="";
 [SettingsUIKeyboardBinding(BindingKeyboard.Enter,"Confirm")][SettingsUISection("General")]public ProxyBinding ConfirmKey{get;set;}
 [SettingsUIKeyboardBinding(BindingKeyboard.Escape,"Cancel")][SettingsUISection("General")]public ProxyBinding CancelKey{get;set;}
 [SettingsUIKeyboardBinding(BindingKeyboard.PageUp,"Raise")][SettingsUISection("General")]public ProxyBinding RaiseKey{get;set;}
 [SettingsUIKeyboardBinding(BindingKeyboard.PageDown,"Lower")][SettingsUISection("General")]public ProxyBinding LowerKey{get;set;}
 [SettingsUIHidden] public bool SnapObjects{get;set;}
 [SettingsUIHidden] public bool SnapNetworks{get;set;}
 [SettingsUIHidden] public bool SnapDirections{get;set;}=true;
 [SettingsUIHidden] public bool SnapAlignment{get;set;}=true;
 [SettingsUIHidden] public bool ShowSnapGuides{get;set;}=true;
 [SettingsUIHidden] public bool RightAngle{get;set;}
 [SettingsUIHidden] public float HeightStep{get;set;}=1f;
 internal const float MinHeightStep=.01f,MaxHeightStep=10000f;
 static readonly float[] fineSteps={.01f,.1f,.25f,.5f,1f};
 internal static bool ValidHeightStep(float step)=>step>=MinHeightStep&&step<=MaxHeightStep;
 internal float NextHeightStep(bool increase){
  var current=EffectiveHeightStep;
  if(increase){
   foreach(var step in fineSteps)if(step>current)return step;
   return System.Math.Min(MaxHeightStep,(float)System.Math.Floor(current)+1);
  }
  if(current>1f)return (float)System.Math.Ceiling(current)-1;
  for(int i=fineSteps.Length-1;i>=0;i--)if(fineSteps[i]<current)return fineSteps[i];
  return MinHeightStep;
 }
 internal void SetHeightStep(float step){
  if(!ValidHeightStep(step))return;
  float value=(float)System.Math.Round((decimal)step,2,System.MidpointRounding.AwayFromZero);
  if(HeightStep==value)return;
  HeightStep=value;ApplyAndSave();
 }
 internal float EffectiveHeightStep=>ValidHeightStep(HeightStep)?HeightStep:1f;
 [SettingsUISection("General"),SettingsUISlider(min=.1f,max=4f,step=.05f,unit="floatTwoFractions")] public float SnapRadius{get;set;}=.75f;
 [SettingsUISection("General")] public bool PerformanceLogging{get;set;}
 string language="auto";
 [SettingsUISection("General")]
 [SettingsUIDropdown(typeof(Settings),nameof(GetLanguages))]
 public string Language{
  get=>language;
  set{if(language==value)return;language=value;if(ReferenceEquals(Mod.Options,this))Locale.Refresh();}
 }
 public DropdownItem<string>[] GetLanguages()=>Locale.Choices();
 public override void SetDefaults(){Language="auto";SnapObjects=SnapNetworks=false;SnapDirections=SnapAlignment=ShowSnapGuides=true;RightAngle=false;SnapRadius=.75f;HeightStep=1f;PerformanceLogging=false;}
}
}

