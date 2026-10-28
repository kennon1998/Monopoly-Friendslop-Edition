string Text(string n) => UnityEngine.Resources.Load<UnityEngine.TextAsset>("GameData/" + n).text;
var data = Monopoly.Core.GameData.Load(Text("board"), Text("deeds"), Text("chance"), Text("community_chest"), Text("rules"));
var host = new UnityEngine.GameObject("CityDump");
var kit = new Monopoly.Game.ModelKit(host.transform);
var city = host.AddComponent<Monopoly.Game.CityView>();
city.Build(kit, data, host.transform, () => 1f);
var sb = new System.Text.StringBuilder("[\n");
var inv = System.Globalization.CultureInfo.InvariantCulture;
foreach (UnityEngine.Transform t in host.transform.Find("City"))
{
    if (t.name != "Tower") continue;
    var boxes = t.OfType<UnityEngine.Transform>().ToList();
    var b0 = boxes[0];
    var m = b0.GetComponent<UnityEngine.Renderer>().sharedMaterial;
    string tex = m.mainTexture != null ? m.mainTexture.name : "none";
    float w = b0.localScale.x, h0 = b0.localScale.y, h = h0;
    // tall: second facade box is boxes[2] (after setback roof)
    bool tall = boxes.Count > 2 && UnityEngine.Mathf.Abs(boxes[1].localScale.y - 0.008f) < 0.001f;
    if (tall) h = h0 + boxes[2].localScale.y;
    bool beacon = boxes.Any(c => c.GetComponent<UnityEngine.MeshFilter>().sharedMesh.name.StartsWith("Sphere"));
    bool spire = boxes.Any(c => c.GetComponent<UnityEngine.MeshFilter>().sharedMesh.name.StartsWith("Cylinder"));
    var c = m.color;
    sb.AppendFormat(inv, "{{\"x\":{0:F4},\"z\":{1:F4},\"y\":{2:F4},\"w\":{3:F4},\"h\":{4:F4},\"tall\":{5},\"tex\":\"{6}\",\"r\":{7:F3},\"g\":{8:F3},\"b\":{9:F3},\"beacon\":{10},\"spire\":{11}}},\n",
        t.position.x, t.position.z, t.position.y, w, h, tall ? "true" : "false", tex, c.r, c.g, c.b, beacon ? "true" : "false", spire ? "true" : "false");
}
sb.Length -= 2; sb.Append("\n]\n");
System.IO.Directory.CreateDirectory("Tools~/Blender");
System.IO.File.WriteAllText("Tools~/Blender/towers.json", sb.ToString());
int n = host.transform.Find("City").OfType<UnityEngine.Transform>().Count(x => x.name == "Tower");
UnityEngine.Object.DestroyImmediate(host);
return n + " towers; TileW=" + Monopoly.Game.BoardLayout.TileWidthWorld + " Half=" + Monopoly.Game.BoardLayout.InnerHalfWorld;
