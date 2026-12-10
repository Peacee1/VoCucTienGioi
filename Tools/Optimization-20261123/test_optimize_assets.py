import importlib.util, json, subprocess, sys, tempfile, unittest
from pathlib import Path
from PIL import Image

SCRIPT=Path(__file__).with_name('optimize_assets.py')
spec=importlib.util.spec_from_file_location('optimizer',SCRIPT)
optimizer=importlib.util.module_from_spec(spec);spec.loader.exec_module(optimizer)

def fixture_meta(guid, mode=1, bad=False):
    return '''fileFormatVersion: 2
guid: GUID
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {}
  isReadable: 0
  maxTextureSize: 2048
  spriteMode: MODE
  textureType: 8
  platformSettings:
  - serializedVersion: 4
    buildTarget: iOS
    maxTextureSize: 2048
    textureFormat: 48
    textureCompression: 1
    compressionQuality: 100
    overridden: 1
  spriteSheet:
    sprites: SPRITES
    outline: []
    nameFileIdTable: {}
  userData:
'''.replace('GUID',guid).replace('MODE',str(mode)).replace('SPRITES', '''
    - name: copied_slice
      rect: {x: 0, y: 0, width: 700, height: 200}
      internalID: 12345''' if bad else '[]')

class AssetOptimizationTests(unittest.TestCase):
    def test_sprite_rectangle_validation_rejects_outside_and_zero(self):
        rects=[{'rect':{'x':0,'y':0,'width':600,'height':600}}, {'rect':{'x':0,'y':0,'width':0,'height':2}}]
        self.assertEqual(len(optimizer.invalid_rects({'spriteMode':2,'spriteSheet':{'sprites':rects}},(512,512))),2)

    def test_apply_remaps_texture_references_preserves_pixels_and_archives(self):
        with tempfile.TemporaryDirectory(prefix='asset-optimizer-test-') as tmp:
            base=Path(tmp);project=base/'project'
            old=project/'Assets/Resources/Mobile/UI/Portraits/Gear-male-helmet-1.png'
            keep=project/'Assets/Resources/Shared/Cultivation/Equipment'/old.name
            old.parent.mkdir(parents=True);keep.parent.mkdir(parents=True)
            Image.new('RGBA',(768,768),(30,80,120,255)).save(old)
            keep.write_bytes(old.read_bytes());before=optimizer.digest(keep)
            Path(str(old)+'.meta').write_text(fixture_meta('a'*32,2),encoding='utf8')
            Path(str(keep)+'.meta').write_text(fixture_meta('b'*32),encoding='utf8')
            scene=project/'Assets/example.unity'
            scene.write_text('m_Texture: {fileID: 2800000, guid: '+('a'*32)+', type: 3}\n',encoding='utf8')
            invalid=project/'Assets/Resources/Mobile/UI/Skills/Banners/example.png'
            invalid.parent.mkdir(parents=True);Image.new('RGBA',(128,128),'red').save(invalid)
            Path(str(invalid)+'.meta').write_text(fixture_meta('c'*32,2,True),encoding='utf8')
            repair=project/'Assets/Editor/RepairSettingsVisuals.cs';repair.parent.mkdir()
            repair.write_text(' static RepairSettingsVisuals(){Guard.Register(Apply);}\n static Rect UV(Texture2D t){return default;}\n static Texture2D Tex(string n){return null;}\n',encoding='utf8')
            archive=base/'archive';report=base/'plan.json'
            subprocess.run([sys.executable,str(SCRIPT),'--project',str(project),'--apply','--archive',str(archive),'--report',str(report)],check=True,capture_output=True)
            plan=json.loads(report.read_text(encoding='utf8'))
            self.assertEqual(plan['guidRemaps'],{'a'*32:'b'*32})
            self.assertFalse(old.exists());self.assertTrue((archive/'Removed'/old.relative_to(project)).exists())
            self.assertIn('b'*32,scene.read_text());self.assertNotIn('a'*32,scene.read_text())
            self.assertEqual(optimizer.digest(keep),before)
            self.assertEqual(optimizer.meta(keep)['TextureImporter']['platformSettings'][0]['maxTextureSize'],512)
            self.assertEqual(optimizer.meta(invalid)['guid'],'c'*32)
            self.assertEqual(optimizer.meta(invalid)['TextureImporter']['spriteMode'],1)
            self.assertIn('Guard.Register(Apply)',repair.read_text())
            self.assertIn('finally{Object.DestroyImmediate(source);}',repair.read_text())
            self.assertTrue(json.loads((archive/'validation.json').read_text())['ok'])

    def test_subsprite_reference_blocks_unsafe_duplicate_removal(self):
        with tempfile.TemporaryDirectory(prefix='asset-optimizer-test-') as tmp:
            project=Path(tmp);old=project/'Assets/Resources/Mobile/UI/Portraits/Gear-test.png'
            keep=project/'Assets/Resources/Shared/Cultivation/Equipment/Gear-test.png'
            old.parent.mkdir(parents=True);keep.parent.mkdir(parents=True)
            Image.new('RGBA',(12,12),'green').save(old);keep.write_bytes(old.read_bytes())
            Path(str(old)+'.meta').write_text(fixture_meta('a'*32,2),encoding='utf8')
            Path(str(keep)+'.meta').write_text(fixture_meta('b'*32),encoding='utf8')
            (project/'Assets/ref.prefab').write_text('m_Sprite: {fileID: 12345, guid: '+('a'*32)+', type: 3}',encoding='utf8')
            plan,_=optimizer.prepare(project)
            self.assertEqual(plan['guidRemaps'],{})
            self.assertTrue(any('Sprite subasset' in x['reason'] for x in plan['excluded']))

    def test_ios_override_can_be_added_to_minimal_meta(self):
        txt='guid: '+('a'*32)+'\nTextureImporter:\n  textureType: 0\n'
        result=optimizer.patch_ios(txt,512)
        imp=optimizer.yaml.safe_load(result)['TextureImporter']
        self.assertEqual(imp['platformSettings'][0]['textureFormat'],48)
        self.assertEqual(imp['platformSettings'][0]['overridden'],1)

if __name__=='__main__':unittest.main(verbosity=2)
