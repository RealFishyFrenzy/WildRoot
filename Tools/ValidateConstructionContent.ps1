$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$root=Split-Path $PSScriptRoot -Parent
Set-Location -LiteralPath $root
$guids=@{}
Get-ChildItem Assets -Recurse -Filter '*.meta' | ForEach-Object {
    $match=[regex]::Match([IO.File]::ReadAllText($_.FullName),'(?m)^guid: ([a-f0-9]{32})')
    if ($match.Success) { $guids[$match.Groups[1].Value]=$_.FullName.Substring(0,$_.FullName.Length-5) }
}
Get-ChildItem 'Library/PackageCache/com.unity.render-pipelines.universal*/Runtime/Materials/Sprite-Lit-Default.mat.meta' | ForEach-Object {
    $guid=[regex]::Match((Get-Content $_.FullName -Raw),'guid: ([a-f0-9]{32})').Groups[1].Value
    $guids[$guid]=$_.FullName.Substring(0,$_.FullName.Length-5)
}
$manifest=Get-Content Docs/ConstructionContent.json -Raw | ConvertFrom-Json
$scene=Get-Content Assets/Scenes/SampleScene.unity -Raw
$catalog=[regex]::Match($scene,'(?s)  handCraftingRecipes:\r?\n(?<entries>(?:  - [^\r\n]+\r?\n)+)').Value
function ValidateReferences($path) {
    $text=Get-Content -LiteralPath $path -Raw
    foreach($match in [regex]::Matches($text,'\{fileID: (-?\d+), guid: ([a-f0-9]{32}), type: \d+\}')) {
        $id=$match.Groups[1].Value; $guid=$match.Groups[2].Value
        if (!$guids.ContainsKey($guid)) {throw "Missing GUID $guid in $path"}
        $target=$guids[$guid]
        if (!(Test-Path -LiteralPath $target)) {throw "Missing asset $target"}
        if ($target -match '\.(prefab|asset|mat)$') {
            $targetText=Get-Content -LiteralPath $target -Raw
            if ($targetText -notmatch "(?m)^--- !u!\d+ &$id(?:\r?`$)") {throw "Missing fileID $id in $target (from $path)"}
        }
    }
}
foreach($entry in $manifest) {
    ValidateReferences $entry.Item; ValidateReferences $entry.Prefab; ValidateReferences $entry.Recipe
    $recipe=Get-Content $entry.Recipe -Raw
    if ($recipe -notmatch 'context: 1' -or $recipe -notmatch 'outputAmount: 1') {throw "Invalid hand recipe $($entry.Recipe)"}
    $guid=[regex]::Match((Get-Content "$($entry.Recipe).meta" -Raw),'guid: ([a-f0-9]{32})').Groups[1].Value
    if (!$catalog.Contains($guid)) {throw "Recipe not registered: $($entry.Recipe)"}
    $item=Get-Content $entry.Item -Raw
    $expected=if($entry.Name -match 'Wall|Fence'){16}elseif($entry.Name -match 'Door|Gate'){4}else{0}
    $spriteSection=$item.Substring($item.IndexOf('  connectedSprites:'))
    if ([regex]::Matches($spriteSection,'fileID: 21300000').Count -ne $expected) {throw "Wrong sprite count: $($entry.Item)"}
}
ValidateReferences 'Assets/Data/Items/Tools/Hammer.asset'; ValidateReferences 'Assets/Data/Recipes/HammerRecipe.asset'
$newComponent=[regex]::Match($scene,'(?s)--- !u!114 &333856459\r?\n.*?(?=--- !u!|\z)').Value
if (!$newComponent.Contains('m_GameObject: {fileID: 333856446}') -or !$scene.Contains('  - component: {fileID: 333856459}')) {throw 'Construction component not attached to player'}
if (!$newComponent.Contains('m_Bits: 65') -or !$newComponent.Contains('guid: 9a5176ae7ebe58748a6a9b202aabf1d0')) {throw 'Placement recovery/mask configuration invalid'}
$ids=@{}
foreach($match in [regex]::Matches($scene,'(?m)^--- !u!\d+ &(-?\d+)')) { $id=$match.Groups[1].Value; if($ids.ContainsKey($id)){throw "Duplicate scene fileID: $id"}; $ids[$id]=$true }
foreach($match in [regex]::Matches($scene,'\{fileID: (-?\d+)\}')) { $id=$match.Groups[1].Value; if($id -ne '0' -and !$ids.ContainsKey($id)){throw "Dangling scene fileID: $id"} }
$files=@(Get-ChildItem Assets/Art/Construction -Filter '*.png' | Sort-Object Name)
$sheet=[Drawing.Bitmap]::new(640,([int][Math]::Ceiling($files.Count/10)*64))
for($i=0;$i -lt $files.Count;$i++) {
    $image=[Drawing.Bitmap]::new($files[$i].FullName)
    if($image.Width -ne 16 -or $image.Height -ne 16){throw 'Unexpected pixel resolution'}
    $colors=@{}
    for($y=0;$y -lt 16;$y++){for($x=0;$x -lt 16;$x++) {
        $color=$image.GetPixel($x,$y)
        if($color.A -notin @(0,255)){throw "Non-binary alpha: $($files[$i].Name)"}
        if($color.A -gt 0){$colors[$color.ToArgb()]=$true}
        for($dy=0;$dy -lt 4;$dy++){for($dx=0;$dx -lt 4;$dx++){$sheet.SetPixel(($i%10)*64+$x*4+$dx,([int][Math]::Floor($i/10))*64+$y*4+$dy,$color)}}
    }}
    if($colors.Count -gt 13 -or $colors.Count -eq 0){throw "Invalid palette: $($files[$i].Name)"}
    $meta=Get-Content "$($files[$i].FullName).meta" -Raw
    foreach($setting in @('spritePixelsToUnits: 16','filterMode: 0','enableMipMap: 0','textureCompression: 0')) {if(!$meta.Contains($setting)){throw "Missing importer setting $setting"}}
    $image.Dispose()
}
$sheet.Save((Join-Path $root 'Docs/ConstructionSprites.png'),[Drawing.Imaging.ImageFormat]::Png); $sheet.Dispose()
Write-Output "PASS: eight construction definitions/prefabs/recipes, hammer references, catalog, scene wiring/local IDs, and $($files.Count) pixel-art sprites."
