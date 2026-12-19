param([Parameter(Mandatory=$true)][string]$SourceAtlas)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = Split-Path $PSScriptRoot -Parent
Set-Location -LiteralPath $root
[IO.Directory]::CreateDirectory((Join-Path $root 'Docs')) | Out-Null
function WriteText($path, $text) { [IO.File]::WriteAllText((Join-Path $root $path), $text.Replace("`r`n", "`n"), [Text.UTF8Encoding]::new($false)) }
function GuidFor($path) {
    if (Test-Path -LiteralPath "$path.meta") { return [regex]::Match([IO.File]::ReadAllText((Join-Path $root "$path.meta")), 'guid: ([a-f0-9]{32})').Groups[1].Value }
    $guid = [guid]::NewGuid().ToString('N'); WriteText "$path.meta" "fileFormatVersion: 2`nguid: $guid`n"; return $guid
}
foreach ($folder in @('Assets/Art/Construction','Assets/Prefabs/Construction','Assets/Data/Construction')) {
    [IO.Directory]::CreateDirectory((Join-Path $root $folder)) | Out-Null
    if (!(Test-Path "$folder.meta")) { WriteText "$folder.meta" "fileFormatVersion: 2`nguid: $([guid]::NewGuid().ToString('N'))`nfolderAsset: yes`nDefaultImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n" }
}
$atlas = [Drawing.Bitmap]::new((Resolve-Path -LiteralPath $SourceAtlas).Path)
$palette = @('231b18','403025','60412c','805132','a56838','c48a4c','dfaa67','28282e','44444e','62636c','81838c','a5a8b0','c4c7cc') | ForEach-Object { [Drawing.ColorTranslator]::FromHtml("#$_") }
function Tile($index) {
    $tile = [Drawing.Bitmap]::new(16,16)
    $col=$index%4; $row=[int][Math]::Floor($index/4)
    for ($y=0;$y -lt 16;$y++) { for ($x=0;$x -lt 16;$x++) {
        $sx=[int][Math]::Floor(($col+($x+0.5)/16)*$atlas.Width/4)
        $sy=[int][Math]::Floor(($row+($y+0.5)/16)*$atlas.Height/4)
        $color=$atlas.GetPixel($sx,$sy)
        if ($color.A -lt 128 -or ($color.R -gt 215 -and $color.G -gt 215 -and $color.B -gt 215)) { continue }
        $nearest=$palette[0]; $best=[double]::PositiveInfinity
        foreach ($candidate in $palette) { $d=[Math]::Pow($candidate.R-$color.R,2)+[Math]::Pow($candidate.G-$color.G,2)+[Math]::Pow($candidate.B-$color.B,2); if ($d -lt $best) {$best=$d; $nearest=$candidate} }
        $tile.SetPixel($x,$y,$nearest)
    }}
    return ,$tile
}
function SaveSprite($name, $bitmap) {
    $path="Assets/Art/Construction/$name.png"
    $bitmap.Save((Join-Path $root $path),[Drawing.Imaging.ImageFormat]::Png)
    $guid=GuidFor $path
    WriteText "$path.meta" @"
fileFormatVersion: 2
guid: $guid
TextureImporter:
  externalObjects: {}
  serializedVersion: 13
  mipmaps:
    enableMipMap: 0
    sRGBTexture: 1
  isReadable: 0
  textureSettings:
    serializedVersion: 2
    filterMode: 0
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  maxTextureSize: 2048
  spriteMode: 1
  spriteExtrude: 0
  spriteMeshType: 1
  alignment: 0
  spritePivot: {x: 0.5, y: 0.5}
  spritePixelsToUnits: 16
  spriteBorder: {x: 0, y: 0, z: 0, w: 0}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 1
  alphaIsTransparency: 1
  textureType: 8
  textureShape: 1
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 100
    crunchedCompression: 0
    overridden: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    physicsShape: []
    bones: []
    spriteID: $([guid]::NewGuid().ToString('N'))
    internalID: 0
    nameFileIdTable: {}
  userData: WildRoot construction; 16px; nearest sample; fixed palette; binary alpha
  assetBundleName: 
  assetBundleVariant: 
"@
    return "{fileID: 21300000, guid: $guid, type: 3}"
}
$sprites=@{}
foreach ($family in @(@('WoodenWall',0),@('WoodenFence',1),@('StoneWall',2))) {
    $source=Tile $family[1]
    for ($mask=0;$mask -lt 16;$mask++) {
        $variant=[Drawing.Bitmap]::new(16,16)
        for ($y=0;$y -lt 16;$y++) {for ($x=0;$x -lt 16;$x++) {
            $center=$x -ge 5 -and $x -le 10 -and $y -ge 5 -and $y -le 10
            $north=($mask -band 1) -ne 0 -and $x -ge 5 -and $x -le 10 -and $y -lt 5
            $east=($mask -band 2) -ne 0 -and $y -ge 5 -and $y -le 10 -and $x -gt 10
            $south=($mask -band 4) -ne 0 -and $x -ge 5 -and $x -le 10 -and $y -gt 10
            $west=($mask -band 8) -ne 0 -and $y -ge 5 -and $y -le 10 -and $x -lt 5
            if ($center -or $north -or $east -or $south -or $west) { $variant.SetPixel($x,$y,$source.GetPixel($x,$y)) }
        }}
        $name="$($family[0])_$mask"; $sprites[$name]=SaveSprite $name $variant; $variant.Dispose()
    }
    $source.Dispose()
}
foreach ($entry in @(@('WoodenFloor',3),@('StoneFloor',4),@('WoodenRoof',5),@('WoodenDoor_0',6),@('WoodenDoor_1',7),@('WoodenDoor_2',8),@('WoodenDoor_3',9),@('WoodenGate_0',10),@('WoodenGate_1',11),@('WoodenGate_2',12),@('WoodenGate_3',13),@('Hammer',14))) {
    $tile=Tile $entry[1]; $sprites[$entry[0]]=SaveSprite $entry[0] $tile; $tile.Dispose()
}
$atlas.Dispose()
$kinds=@('WoodenWall','WoodenFence','WoodenFloor','WoodenDoor','WoodenGate','StoneWall','StoneFloor','WoodenRoof')
$layers=@(1,1,0,1,1,1,0,2); $costs=@(3,2,2,4,3,4,3,2)
$scriptGuid=GuidFor 'Assets/Scripts/Items/ConstructionItem.cs'
$recipeGuid=GuidFor 'Assets/Scripts/Crafting/CraftingRecipe.cs'
$woodGuid=GuidFor 'Assets/Data/Items/Wood.asset'; $stoneGuid=GuidFor 'Assets/Data/Items/Stone.asset'
$prefabTemplate=[IO.File]::ReadAllText((Join-Path $root 'Assets/Prefabs/WoodenWall.prefab'))
$itemTemplate=[IO.File]::ReadAllText((Join-Path $root 'Assets/Data/WoodenWall.asset'))
$header=$itemTemplate.Substring(0,$itemTemplate.IndexOf('  m_Script:'))
$recipeRefs=@(); $manifest=@()
for ($kind=0;$kind -lt $kinds.Count;$kind++) {
    $name=$kinds[$kind]; $label=$name -creplace '(?<=[a-z])(?=[A-Z])',' '
    $itemPath=if($kind -eq 0){'Assets/Data/WoodenWall.asset'}else{"Assets/Data/Construction/$name.asset"}
    $prefabPath=if($kind -eq 0){'Assets/Prefabs/WoodenWall.prefab'}else{"Assets/Prefabs/Construction/$name.prefab"}
    $recipePath="Assets/Data/Recipes/${name}Recipe.asset"
    $itemGuid=GuidFor $itemPath; $prefabGuid=GuidFor $prefabPath; $assetRecipeGuid=GuidFor $recipePath
    $iconName=if($kind -in @(0,1,5)){"${name}_10"}elseif($kind -in @(3,4)){"${name}_0"}else{$name}
    $icon=$sprites[$iconName]
    $prefab=$prefabTemplate -replace 'm_Name: WoodenWall',"m_Name: $name"
    $prefab=[regex]::Replace($prefab,'m_LocalPosition: \{[^\r\n]+\}', 'm_LocalPosition: {x: 0, y: 0, z: 0}')
    $prefab=[regex]::Replace($prefab,'m_Sprite: \{[^\r\n]+\}',"m_Sprite: $icon")
    $prefab=[regex]::Replace($prefab,'m_Color: \{[^\r\n]+\}', 'm_Color: {r: 1, g: 1, b: 1, a: 1}')
    $order=if($layers[$kind] -eq 0){-1}elseif($layers[$kind] -eq 2){30}else{5}
    $prefab=$prefab -replace 'm_SortingOrder: \d+',"m_SortingOrder: $order"
    if($layers[$kind] -ne 1) { $prefab=[regex]::Replace($prefab,'(?s)(BoxCollider2D:.*?m_Enabled:) 1','$1 0') }
    WriteText $prefabPath $prefab
    $connected=if($kind -in @(0,1,5)){"`n"+((0..15|ForEach-Object{"  - $($sprites["${name}_$_"])"}) -join "`n")}else{' []'}
    $doorway=if($kind -in @(3,4)){"`n"+((0..3|ForEach-Object{"  - $($sprites["${name}_$_"])"}) -join "`n")}else{' []'}
    WriteText $itemPath ($header+@"
  m_Script: {fileID: 11500000, guid: $scriptGuid, type: 3}
  m_Name: $name
  m_EditorClassIdentifier: Assembly-CSharp::ConstructionItem
  itemName: $label
  icon: $icon
  stackable: 1
  maxStack: 99
  consumable: 0
  layer: $($layers[$kind])
  structurePrefab: {fileID: 5827721876337077667, guid: $prefabGuid, type: 3}
  allowedTerrain: 0100000002000000
  kind: $kind
  connectedSprites:$connected
  doorwaySprites:$doorway
"@)
    $resource=if($kind -in @(5,6)){$stoneGuid}else{$woodGuid}
    WriteText $recipePath ($header+@"
  m_Script: {fileID: 11500000, guid: $recipeGuid, type: 3}
  m_Name: ${name}Recipe
  m_EditorClassIdentifier: Assembly-CSharp::CraftingRecipe
  recipeName: $label
  context: 1
  ingredients:
  - item: {fileID: 11400000, guid: $resource, type: 2}
    amount: $($costs[$kind])
  outputItem: {fileID: 11400000, guid: $itemGuid, type: 2}
  outputAmount: 1
"@)
    $recipeRefs += "  - {fileID: 11400000, guid: $assetRecipeGuid, type: 2}"
    $manifest += [pscustomobject]@{Name=$label;Item=$itemPath;Prefab=$prefabPath;Recipe=$recipePath;Cost=$costs[$kind]}
}
$hammerPath='Assets/Data/Items/Tools/Hammer.asset'; $hammer=[IO.File]::ReadAllText((Join-Path $root $hammerPath))
$hammer=[regex]::Replace($hammer,'(?m)^  itemName:.*$', '  itemName: Hammer')
$hammer=[regex]::Replace($hammer,'(?m)^  icon:.*$', "  icon: $($sprites['Hammer'])")
$hammer=$hammer -replace 'toolType: \d+','toolType: 8' -replace 'stackable: \d+','stackable: 0' -replace 'unbreakable: \d+','unbreakable: 1'
WriteText $hammerPath $hammer
$hammerGuid=GuidFor $hammerPath; $hammerRecipe='Assets/Data/Recipes/HammerRecipe.asset'; $hammerRecipeGuid=GuidFor $hammerRecipe
WriteText $hammerRecipe ($header+@"
  m_Script: {fileID: 11500000, guid: $recipeGuid, type: 3}
  m_Name: HammerRecipe
  m_EditorClassIdentifier: Assembly-CSharp::CraftingRecipe
  recipeName: Hammer
  context: 1
  ingredients:
  - item: {fileID: 11400000, guid: $woodGuid, type: 2}
    amount: 2
  - item: {fileID: 11400000, guid: $stoneGuid, type: 2}
    amount: 2
  outputItem: {fileID: 11400000, guid: $hammerGuid, type: 2}
  outputAmount: 1
"@)
$recipeRefs += "  - {fileID: 11400000, guid: $hammerRecipeGuid, type: 2}"
$scenePath='Assets/Scenes/SampleScene.unity'; $scene=[IO.File]::ReadAllText((Join-Path $root $scenePath))
$catalog=[regex]::Match($scene,'(?s)  handCraftingRecipes:\r?\n(?<entries>(?:  - [^\r\n]+\r?\n)+)')
if (!$catalog.Success) { throw 'Cannot locate explicit recipe catalog' }
$existing=$catalog.Groups['entries'].Value
foreach($reference in $recipeRefs) { if (!$existing.Contains($reference)) { $existing += "$reference`n" } }
$scene=$scene.Replace($catalog.Value,"  handCraftingRecipes:`n$existing")
$placementGuid=GuidFor 'Assets/Scripts/Player/ConstructionPlacement.cs'
if (!$scene.Contains("guid: $placementGuid")) {
    $anchor='  - component: {fileID: 333856458}'
    if (!$scene.Contains($anchor)) {throw 'Player component anchor missing'}
    $scene=$scene.Replace($anchor,"$anchor`n  - component: {fileID: 333856459}")
    $component=@"
--- !u!114 &333856459
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: 333856446}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: $placementGuid, type: 3}
  m_Name:
  m_EditorClassIdentifier: Assembly-CSharp::ConstructionPlacement
  placementDistance: 3
  obstacleLayers:
    serializedVersion: 2
    m_Bits: 65
  previewSortingOrder: 100
  recoveredItemDropPrefab: {fileID: 7657241960088815776, guid: 9a5176ae7ebe58748a6a9b202aabf1d0, type: 3}
"@
    $scene=$scene.Replace('--- !u!1660057539',"$component`n--- !u!1660057539")
    if (!$scene.Contains('--- !u!114 &333856459')) { throw 'Scene roots anchor missing' }
}
WriteText $scenePath $scene
foreach($script in @('ConstructionKind','ConstructionRecord','ConstructionView')) { GuidFor "Assets/Scripts/World/$script.cs" | Out-Null }
$manifest | ConvertTo-Json | ForEach-Object { WriteText 'Docs/ConstructionContent.json' $_ }
Write-Output "Configured $($manifest.Count) construction pieces, hammer, nine hand recipes, and saved scene wiring."
