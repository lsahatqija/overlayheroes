param(
    [Parameter(Mandatory = $true)]
    [string] $SourcePath
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$outputRoot = Join-Path $projectRoot 'Assets\Resources\Dialogue\QuipDialogue\Enemies'
$scriptGuid = '7047112ebe1f454580b87313671ad65d'
$utf8 = [System.Text.UTF8Encoding]::new($false)

$enemyMap = @{
    'Acolyte' = @{ Class = 'Acolyte'; Id = 5 }
    'Death Knight' = @{ Class = 'DeathKnight'; Id = 11 }
    'Ghoul' = @{ Class = 'Ghoul'; Id = 10 }
    'Golem' = @{ Class = 'BoneGolem'; Id = 9 }
    'Lich' = @{ Class = 'Lich'; Id = 8 }
    'Necromancer' = @{ Class = 'Necromancer'; Id = 7 }
    'Revenant King' = @{ Class = 'RevenantKing'; Id = 6 }
    'Skeleton Archer' = @{ Class = 'SkeletonArcher'; Id = 4 }
    'Skeleton Warrior' = @{ Class = 'SkeletonSoldier'; Id = 3 }
    'Wraith' = @{ Class = 'Wraith'; Id = 2 }
    'Matron' = @{ Class = 'Matron'; Id = 20 }
    'Sorcerer' = @{ Class = 'Sorcerer'; Id = 18 }
    'Demon Wizard' = @{ Class = 'Wizard'; Id = 16 }
    'Flesh Harvester' = @{ Class = 'FleshHarvester'; Id = 22 }
    'Hellhound' = @{ Class = 'Hellhound'; Id = 23 }
    'Hellknight' = @{ Class = 'HellKnight'; Id = 21 }
    'Imp' = @{ Class = 'Imp'; Id = 19 }
    'Incubus' = @{ Class = 'Incubus'; Id = 17 }
    'Jailer' = @{ Class = 'Jailer'; Id = 15 }
    'Overlord' = @{ Class = 'Overlord'; Id = 14 }
    'Possessor' = @{ Class = 'Possessor'; Id = 13 }
    'Succubus' = @{ Class = 'Succubus'; Id = 12 }
    'Bog Zombie' = @{ Class = 'BogZombie'; Id = 30 }
    'Drowner' = @{ Class = 'Drowner'; Id = 31 }
    'Fungal Fey' = @{ Class = 'FungalFey'; Id = 28 }
    'Fungal Horror' = @{ Class = 'FungalHorror'; Id = 32 }
    'Fungal Mage' = @{ Class = 'FungalMage'; Id = 33 }
    'Fungal Thrall' = @{ Class = 'FungalThrall'; Id = 34 }
    'Hollowcap Sentinel' = @{ Class = 'HollowcapSentinel'; Id = 27 }
    'Pestilent Croaker' = @{ Class = 'PestilentCroaker'; Id = 26 }
    'Plague Nymph' = @{ Class = 'PlagueNymph'; Id = 25 }
    'Plague Rat' = @{ Class = 'PlagueRat'; Id = 35 }
    'Rotting Behemoth' = @{ Class = 'RottingBehemoth'; Id = 29 }
    'Swamp Hag' = @{ Class = 'SwampHag'; Id = 36 }
    'Swamp Witch' = @{ Class = 'SwampWitch'; Id = 24 }
    'Zombiebara' = @{ Class = 'ZombieBara'; Id = 37 }
}

$zoneMap = @{
    'Undead Crypts' = 'UndeadCrypts'
    'Demonic Abyss' = 'DemonicAbyss'
    'Cursed Swamp' = 'CursedSwamp'
}

$triggerMap = @{
    'Spawn' = @{ Name = 'Spawn'; Id = 12; RegularChance = '0.12'; BossChance = '0.3'; Cooldown = 1; Seconds = 15 }
    'Damage taken' = @{ Name = 'DamageTaken'; Id = 6; RegularChance = '0.03'; BossChance = '0.05'; Cooldown = 0; Seconds = 15 }
    'Damage dealt' = @{ Name = 'DamageDealt'; Id = 5; RegularChance = '0.03'; BossChance = '0.05'; Cooldown = 0; Seconds = 15 }
    'Healed' = @{ Name = 'Healed'; Id = 8; RegularChance = '0.12'; BossChance = '0.2'; Cooldown = 0; Seconds = 15 }
    'Ability used' = @{ Name = 'AbilityUsed'; Id = 7; RegularChance = '0.12'; BossChance = '0.25'; Cooldown = 0; Seconds = 12 }
    'Dodge' = @{ Name = 'Dodge'; Id = 14; RegularChance = '0.1'; BossChance = '0.15'; Cooldown = 0; Seconds = 12 }
    'Death' = @{ Name = 'Death'; Id = 3; RegularChance = '0.08'; BossChance = '0.3'; Cooldown = 1; Seconds = 15 }
    'Hero death' = @{ Name = 'HeroDeath'; Id = 13; RegularChance = '0.35'; BossChance = '0.6'; Cooldown = 1; Seconds = 15 }
}

function Write-Utf8File([string] $path, [string] $content) {
    [System.IO.File]::WriteAllText($path, $content.Replace("`r`n", "`n"), $utf8)
}

function Ensure-Folder([string] $path) {
    if (-not [System.IO.Directory]::Exists($path)) {
        [System.IO.Directory]::CreateDirectory($path) | Out-Null
    }
    $metaPath = "$path.meta"
    if (-not [System.IO.File]::Exists($metaPath)) {
        $guid = [Guid]::NewGuid().ToString('N')
        Write-Utf8File $metaPath "fileFormatVersion: 2`nguid: $guid`nfolderAsset: yes`nDefaultImporter:`n  externalObjects: {}`n  userData:`n  assetBundleName:`n  assetBundleVariant:`n"
    }
}

Ensure-Folder $outputRoot

$bossIds = @{}
Get-ChildItem (Join-Path $projectRoot 'Assets\Resources\EnemyData') -Recurse -Filter '*.asset' | ForEach-Object {
    $content = [System.IO.File]::ReadAllText($_.FullName, $utf8)
    if ($content -match '(?m)^  EnemyClass: (\d+)\r?$') {
        $enemyClassId = [int]$Matches[1]
        if ($content -match '(?m)^  EnemyType: 3\r?$') {
            $bossIds[$enemyClassId] = $true
        }
    }
}

$zone = $null
$enemy = $null
$trigger = $null
$entries = [System.Collections.Generic.List[object]]::new()

foreach ($line in [System.IO.File]::ReadAllLines($SourcePath, $utf8)) {
    if ($line -match '^### ([^#].+)$') {
        if ($zoneMap.ContainsKey($Matches[1])) { $zone = $zoneMap[$Matches[1]] }
        continue
    }
    if ($line -match '^#### (.+)$') {
        $name = $Matches[1]
        if (-not $enemyMap.ContainsKey($name)) { throw "Unknown enemy heading: $name" }
        $enemy = $enemyMap[$name]
        $trigger = $null
        continue
    }
    if ($line -match '^\*\*(.+)\*\*$') {
        $name = $Matches[1]
        $trigger = if ($triggerMap.ContainsKey($name)) { $triggerMap[$name] } else { $null }
        continue
    }
    if ($zone -and $enemy -and $trigger -and $line -match '^- (.+)$') {
        $text = $Matches[1].Trim()
        if ($text.Length -eq 1 -and [int][char]$text[0] -eq 0x2014) { continue }
        if ($text -match '^\*(.+)\*$') { $text = '<i>' + $Matches[1] + '</i>' }
        $entries.Add([pscustomobject]@{ Zone = $zone; Enemy = $enemy; Trigger = $trigger; Text = $text })
    }
}

$expectedEnemies = ($entries | ForEach-Object { $_.Enemy.Class } | Sort-Object -Unique).Count
if ($expectedEnemies -ne 36) { throw "Expected 36 enemies, parsed $expectedEnemies." }

$groups = $entries | Group-Object { "$($_.Zone)|$($_.Enemy.Class)|$($_.Trigger.Name)" }
foreach ($group in $groups) {
    $index = 0
    foreach ($entry in $group.Group) {
        $index++
        $zonePath = Join-Path $outputRoot $entry.Zone
        $enemyPath = Join-Path $zonePath $entry.Enemy.Class
        Ensure-Folder $zonePath
        Ensure-Folder $enemyPath

        $baseName = '{0}.{1}.{2:D2}' -f $entry.Enemy.Class, $entry.Trigger.Name, $index
        $assetPath = Join-Path $enemyPath "$baseName.asset"
        $metaPath = "$assetPath.meta"
        $chance = if ($bossIds.ContainsKey([int]$entry.Enemy.Id)) { $entry.Trigger.BossChance } else { $entry.Trigger.RegularChance }
        $jsonText = ConvertTo-Json $entry.Text -Compress
        $asset = @"
%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!114 &11400000
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: 0}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: $scriptGuid, type: 3}
  m_Name: $baseName
  m_EditorClassIdentifier:
  Actor: $(1000 + [int]$entry.Enemy.Id)
  Trigger: $($entry.Trigger.Id)
  Text: $jsonText
  Chance: $chance
  Cooldown: $($entry.Trigger.Cooldown)
  CooldownSeconds: $($entry.Trigger.Seconds)
  CooldownWaves: 1
"@
        Write-Utf8File $assetPath $asset
        if (-not [System.IO.File]::Exists($metaPath)) {
            $guid = [Guid]::NewGuid().ToString('N')
            Write-Utf8File $metaPath "fileFormatVersion: 2`nguid: $guid`nNativeFormatImporter:`n  externalObjects: {}`n  mainObjectFileID: 11400000`n  userData:`n  assetBundleName:`n  assetBundleVariant:`n"
        }
    }
}

Write-Output "Generated $($entries.Count) quip assets for $expectedEnemies enemies in $($groups.Count) non-empty trigger pools."
