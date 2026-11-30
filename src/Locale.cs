using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Colossal;
using Game.SceneFlow;
using Game.UI.Localization;
using Game.UI.Widgets;
using Newtonsoft.Json;

namespace StairBuilder {
 internal sealed class Locale : IDictionarySource {
  static readonly Dictionary<string,string> names=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){
   {"en-US","English"},{"ko-KR","한국어"},{"zh-HANS","简体中文"},{"zh-HANT","繁體中文"},
   {"ja-JP","日本語"},{"pt-BR","Português (Brasil)"},{"es-ES","Español"},{"fr-FR","Français"},
   {"de-DE","Deutsch"},{"ru-RU","Русский"},{"ar-SA","العربية الفصحى"},{"arz-EG","العربية المصرية"},
   {"bn-BD","বাংলা"},{"ha-NG","Hausa"},{"hi-IN","हिन्दी"},{"id-ID","Bahasa Indonesia"},
   {"mr-IN","मराठी"},{"pcm-NG","Naijá (Nigerian Pidgin)"},{"sw-KE","Kiswahili"},
   {"te-IN","తెలుగు"},{"ur-PK","اردو"},{"vi-VN","Tiếng Việt"}
  };
  static readonly Dictionary<string,Dictionary<string,string>> cache=new Dictionary<string,Dictionary<string,string>>(StringComparer.OrdinalIgnoreCase);
  static readonly Dictionary<string,Locale> sources=new Dictionary<string,Locale>();
  readonly string gameLanguage;
  Locale(string id){gameLanguage=id;}

  internal static string Resolve(string setting,string game){
   if(setting!=null&&names.ContainsKey(setting))return setting;
   game=(game??"").Replace('_','-');
   if(names.ContainsKey(game))return game;
   string language=game.Split('-')[0].ToLowerInvariant();
   if(language=="zh")return game.IndexOf("Hant",StringComparison.OrdinalIgnoreCase)>=0||game.EndsWith("-TW",StringComparison.OrdinalIgnoreCase)||game.EndsWith("-HK",StringComparison.OrdinalIgnoreCase)||game.EndsWith("-MO",StringComparison.OrdinalIgnoreCase)?"zh-HANT":"zh-HANS";
   if(game.Equals("ar-EG",StringComparison.OrdinalIgnoreCase))return "arz-EG";
   foreach(var id in names.Keys)if(id.StartsWith(language+"-",StringComparison.OrdinalIgnoreCase))return id;
   return "en-US";
  }
  internal static DropdownItem<string>[] Choices(){
   var options=new List<DropdownItem<string>>{new DropdownItem<string>{value="auto",displayName=LocalizedString.Id("StairBuilder.gameLanguage")}};
   foreach(var entry in names)options.Add(new DropdownItem<string>{value=entry.Key,displayName=LocalizedString.Value(entry.Value)});
   return options.ToArray();
  }
  internal static void Register(){
   var manager=GameManager.instance.localizationManager;
   foreach(var id in manager.GetSupportedLocales().Union(names.Keys,StringComparer.OrdinalIgnoreCase)){
    var source=new Locale(id);sources.Add(id,source);manager.AddSource(id,source);
   }
  }
  internal static void Refresh(){if(sources.Count>0)GameManager.instance.localizationManager.ReloadActiveLocale();}
  internal static void Unregister(){
   foreach(var pair in sources)GameManager.instance.localizationManager.RemoveSource(pair.Key,pair.Value);
   sources.Clear();cache.Clear();
  }
  public IEnumerable<KeyValuePair<string,string>> ReadEntries(IList<IDictionaryEntryError> errors,Dictionary<string,int> counts){
   string id=Resolve(Mod.Options?.Language,gameLanguage);
   if(!cache.TryGetValue(id,out var entries)){
    using(var stream=typeof(Locale).Assembly.GetManifestResourceStream("StairBuilder.lang."+id+".json"))
    using(var reader=new StreamReader(stream))entries=JsonConvert.DeserializeObject<Dictionary<string,string>>(reader.ReadToEnd());
    cache.Add(id,entries);
   }
   return entries;
  }
  public void Unload(){}
 }
}
