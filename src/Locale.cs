using System.Collections.Generic;
using System.IO;
using Colossal;
using Newtonsoft.Json;
namespace StairBuilder {
internal sealed class Locale:IDictionarySource {
 readonly Dictionary<string,string> entries;
 internal Locale(bool korean){
  // Embed the same JSON shipped for I18n Everywhere; no dependency on its presence.
  var resource="StairBuilder.lang."+(korean?"ko-KR":"en-US")+".json";
  using(var stream=typeof(Locale).Assembly.GetManifestResourceStream(resource))
  using(var reader=new StreamReader(stream))
   entries=JsonConvert.DeserializeObject<Dictionary<string,string>>(reader.ReadToEnd());
 }
 public IEnumerable<KeyValuePair<string,string>> ReadEntries(IList<IDictionaryEntryError> errors,Dictionary<string,int> counts){return entries;}
 public void Unload(){}
}
}
