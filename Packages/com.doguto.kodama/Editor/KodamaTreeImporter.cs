using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace Kodama.Editor
{
    // .kodama.xml を KodamaTreeAsset にする. 普通の .xml は、インスペクターでこの Importer を選んだときだけ
    [ScriptedImporter(1, new[] { "kodama.xml" }, new[] { "xml" })]
    public sealed class KodamaTreeImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext ctx)
        {
            // 誤りがあってもアセットは作る. 作らないと、直すまでインスペクターの参照が切れる
            var asset = ScriptableObject.CreateInstance<KodamaTreeAsset>();
            asset.Path = ctx.assetPath;
            asset.Text = File.ReadAllText(ctx.assetPath);
            ctx.AddObjectToAsset("tree", asset);
            ctx.SetMainObject(asset);

            try
            {
                XmlParser.Parse(asset.Text, asset.Path);
            }
            catch (KodamaBuildException exception)
            {
                ctx.LogImportError(exception.Message, asset);
            }
        }
    }
}
