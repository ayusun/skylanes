import os
import hashlib

def get_guid(relative_path):
    # Deterministic GUID from relative path
    norm = relative_path.replace("\\", "/").lower()
    return hashlib.md5(f"skyroads_{norm}".encode('utf-8')).hexdigest()

def make_script_meta(rel_path):
    guid = get_guid(rel_path)
    return f"""fileFormatVersion: 2
guid: {guid}
MonoImporter:
  externalObjects: {{}}
  serializedVersion: 2
  defaultReferences: []
  executionOrder: 0
  icon: {{instanceID: 0}}
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""

def make_folder_meta(rel_path):
    guid = get_guid(rel_path)
    return f"""fileFormatVersion: 2
guid: {guid}
folderAsset: yes
DefaultImporter:
  externalObjects: {{}}
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""

def make_sprite_meta(rel_path):
    guid = get_guid(rel_path)
    return f"""fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 12
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
  isReadable: 1
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMasterTextureLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 0
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 0
    wrapV: 0
    wrapW: 0
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: 64
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationDetail: -1
  textureType: 8
  textureShape: 1
  singleChannelComponent: 0
  flipbook: 0
  platformSettings: []
  targets: {{}}
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""

def make_scene_meta(rel_path):
    guid = get_guid(rel_path)
    return f"""fileFormatVersion: 2
guid: {guid}
DefaultImporter:
  externalObjects: {{}}
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""

def main():
    root = "Assets"
    for dirpath, dirnames, filenames in os.walk(root):
        rel_dir = os.path.relpath(dirpath, ".")
        if rel_dir != "Assets":
            meta_path = dirpath + ".meta"
            if not os.path.exists(meta_path):
                with open(meta_path, "w", encoding="utf-8") as f:
                    f.write(make_folder_meta(rel_dir))
                print(f"Created folder meta: {meta_path}")

        for f in filenames:
            if f.endswith(".meta"):
                continue
            fpath = os.path.join(dirpath, f)
            rel_path = os.path.relpath(fpath, ".")
            meta_path = fpath + ".meta"
            
            content = None
            if f.endswith(".cs"):
                content = make_script_meta(rel_path)
            elif f.endswith(".png"):
                content = make_sprite_meta(rel_path)
            elif f.endswith(".unity"):
                content = make_scene_meta(rel_path)

            if content:
                with open(meta_path, "w", encoding="utf-8") as mf:
                    mf.write(content)
                print(f"Created meta: {meta_path} (GUID: {get_guid(rel_path)})")

if __name__ == "__main__":
    main()
