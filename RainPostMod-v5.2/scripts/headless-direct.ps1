param(
    [Parameter(Mandatory=$true)][string]$Managed,
    [Parameter(Mandatory=$true)][string]$Plugin
)

$ErrorActionPreference = 'Stop'

$gameRoot = Split-Path -Parent (Split-Path -Parent $managed)
$core = Join-Path $gameRoot 'BepInEx\core'

[AppDomain]::CurrentDomain.add_AssemblyResolve({
    param($sender, $eventArgs)
    $simpleName = ($eventArgs.Name -split ',')[0]
    foreach ($dir in @($managed, $core)) {
        $candidate = Join-Path $dir ($simpleName + '.dll')
        if (Test-Path -LiteralPath $candidate) {
            return [Reflection.Assembly]::LoadFrom($candidate)
        }
    }
    return $null
})

[Reflection.Assembly]::LoadFrom((Join-Path $managed 'UnityEngine.dll')) | Out-Null
[Reflection.Assembly]::LoadFrom((Join-Path $managed 'UnityEngine.CoreModule.dll')) | Out-Null
[Reflection.Assembly]::LoadFrom((Join-Path $core '0Harmony.dll')) | Out-Null
[Reflection.Assembly]::LoadFrom((Join-Path $core 'BepInEx.dll')) | Out-Null
$dataAsm = [Reflection.Assembly]::LoadFrom((Join-Path $managed 'RainPost.Data.dll'))
$bizAsm = [Reflection.Assembly]::LoadFrom((Join-Path $managed 'RainPost.Business.dll'))
$pluginAsm = [Reflection.Assembly]::LoadFrom($plugin)

$collectionType = $dataAsm.GetType('RainPost.CollectionData')
$drawPatchType = $pluginAsm.GetType('RainPostTweaks.CharacterBannerDrawPatch')
$drawPrefix = $drawPatchType.GetMethod('Prefix', [Reflection.BindingFlags]'NonPublic,Static')
$bannerStateType = $pluginAsm.GetType('RainPostTweaks.BannerState')
$bannerField = $bannerStateType.GetField('SelectedCharacter')

$collection = $collectionType.GetConstructor([Type]::EmptyTypes).Invoke($null)
$collection.stamps = 10000000
[System.Random]$rng = [System.Random]::new(20261225)
$failures = 0

foreach ($who in 0..2) {
    $bannerField.SetValue($null, $who)
    $pages = 0; $weapons = 0; $skins = 0; $wrongWeapon = 0; $wrongSkin = 0

    for ($i = 0; $i -lt 50000; $i++) {
        $callArgs = [object[]]@($collection, $rng, $null)
        $handled = [bool]$drawPrefix.Invoke($null, $callArgs)
        if ($handled) { throw 'Draw prefix did not skip original method' }
        $award = $callArgs[2]
        $item = [int]$award.item

        if ($item -eq 0) { $pages++ }
        elseif ($item -ge 2 -and $item -le 4) {
            $weapons++
            if (($item - 2) -ne $who) { $wrongWeapon++ }
        }
        elseif ($item -ge 5) {
            $skins++
            if ((($item - 5) % 3) -ne $who) { $wrongSkin++ }
        }
        else { throw "Unexpected item $item" }
    }

    Write-Output ("BANNER {0}: pages={1} weapons={2} skins={3} wrongWeapon={4} wrongSkin={5}" -f $who,$pages,$weapons,$skins,$wrongWeapon,$wrongSkin)
    if ($wrongWeapon -ne 0 -or $wrongSkin -ne 0 -or $weapons -eq 0 -or $skins -eq 0) { $failures++ }
}

$catalogType = $dataAsm.GetType('RainPost.Catalog')
$catalogPatchType = $pluginAsm.GetType('RainPostTweaks.ExtraCardsInstallPatch')
$catalogPrefix = $catalogPatchType.GetMethod('Prefix', [Reflection.BindingFlags]'NonPublic,Static')

$cardType = $dataAsm.GetType('RainPost.CardData')
$effectType = $dataAsm.GetType('RainPost.EffectData')
$enemyType = $dataAsm.GetType('RainPost.EnemyData')
$intentType = $dataAsm.GetType('RainPost.Intent')
$relicType = $dataAsm.GetType('RainPost.RelicData')
$eventType = $dataAsm.GetType('RainPost.EventData')

$cards = [Array]::CreateInstance($cardType, 5)
for ($i = 0; $i -lt 5; $i++) {
    $card = [Activator]::CreateInstance($cardType)
    $card.id = $i + 1
    $card.cost = 1
    $card.reward = $true
    $effect = [Activator]::CreateInstance($effectType)
    $effect.kind = 'Damage'
    $effect.amount = 1
    $effects = [Array]::CreateInstance($effectType, 1)
    $effects[0] = $effect
    $card.effects = $effects
    $cards[$i] = $card
}

$prefixArgs = [object[]]::new(1)
$prefixArgs[0] = $cards
$catalogPrefix.Invoke($null, $prefixArgs) | Out-Null
$patchedCards = [Array]$prefixArgs[0]
Write-Output ("PATCHED_CARD_COUNT={0}" -f $patchedCards.Length)
if ($patchedCards.Length -ne 13) { $failures++ }

$newCardIds = 26..30
$legacyCardIds = 31..33
foreach ($id in $newCardIds) {
    $card = $patchedCards | Where-Object { $_.id -eq $id } | Select-Object -First 1
    if ($null -eq $card -or -not $card.reward) {
        Write-Output "NEW_CARD_NOT_REWARD=$id"
        $failures++
    }
}
foreach ($id in $legacyCardIds) {
    $card = $patchedCards | Where-Object { $_.id -eq $id } | Select-Object -First 1
    if ($null -eq $card -or $card.reward) {
        Write-Output "LEGACY_CARD_STILL_REWARD=$id"
        $failures++
    }
}

$enemies = [Array]::CreateInstance($enemyType, 3)
for ($i = 0; $i -lt 3; $i++) {
    $enemy = [Activator]::CreateInstance($enemyType)
    $enemy.hp = 10
    $enemy.title = 'Test Enemy'
    $intent = [Activator]::CreateInstance($intentType)
    $intent.attack = 1
    $turns = [Array]::CreateInstance($intentType, 1)
    $turns[0] = $intent
    $enemy.turns = $turns
    $manifests = New-Object int[] 1
    $manifests[0] = 0
    $enemy.manifests = $manifests
    $enemy.secondPhase = New-Object int[] 0
    $enemies[$i] = $enemy
}
$relics = [Array]::CreateInstance($relicType, 3)
for ($i = 0; $i -lt 3; $i++) { $relics[$i] = [Activator]::CreateInstance($relicType) }
$events = [Array]::CreateInstance($eventType, 1)
$events[0] = [Activator]::CreateInstance($eventType)

$installArgs = [object[]]::new(4)
$installArgs[0] = $patchedCards
$installArgs[1] = $enemies
$installArgs[2] = $relics
$installArgs[3] = $events
$installMethod = $catalogType.GetMethod('Install', [Reflection.BindingFlags]'NonPublic,Static')
$installMethod.Invoke($null, $installArgs) | Out-Null
$rewards = @($catalogType.GetProperty('Rewards').GetValue($null))
$missing = @($newCardIds | Where-Object { $rewards -notcontains $_ })
$unexpectedLegacy = @($legacyCardIds | Where-Object { $rewards -contains $_ })
Write-Output ("REWARD_COUNT={0}; MISSING={1}; LEGACY_IN_REWARDS={2}" -f $rewards.Count, ($missing -join ','), ($unexpectedLegacy -join ','))
if ($rewards.Count -ne 10 -or $missing.Count -gt 0 -or $unexpectedLegacy.Count -gt 0) { $failures++ }

$shopStateType = $pluginAsm.GetType('RainPostTweaks.ShopUiState')
$shopActiveField = $shopStateType.GetField('Active')
$shopCardField = $shopStateType.GetField('LastCardId')
$textPatchType = $pluginAsm.GetType('RainPostTweaks.ShopCostTextPatch')
$textPrefix = $textPatchType.GetMethod('Prefix', [Reflection.BindingFlags]'NonPublic,Static')
$cardWord = [string]([char]0x5361 + [char]0x724c)
$dotWord = [char]0x00B7
$feeWord = [char]0x8D39
$coinWord = -join @(0x661F, 0x90AE, 0x5E01 | ForEach-Object { [char]$_ })

$shopActiveField.SetValue($null, $true)
foreach ($case in @(@(26, 1), @(30, 2))) {
    $shopCardField.SetValue($null, [int]$case[0])
    $textArgs = [object[]]::new(1)
    $textArgs[0] = $cardWord + '  ' + $dotWord + '  45'
    $textPrefix.Invoke($null, $textArgs) | Out-Null
    $text = [string]$textArgs[0]
    $expectedCost = [string]$case[1] + $feeWord
    $expectedPrice = '45' + $coinWord
    Write-Output ("SHOP_CARD {0}: {1}" -f $case[0], $text)
    if (-not $text.Contains($expectedCost) -or -not $text.Contains($expectedPrice)) {
        Write-Output ("EXPECTED_COST={0}; EXPECTED_PRICE={1}" -f $expectedCost, $expectedPrice)
        $failures++
    }
}

$shopActiveField.SetValue($null, $false)
$original = $cardWord + '  ' + $dotWord + '  45'
$inactiveArgs = [object[]]::new(1)
$inactiveArgs[0] = $original
$textPrefix.Invoke($null, $inactiveArgs) | Out-Null
if ([string]$inactiveArgs[0] -ne $original) {
    Write-Output 'SHOP_TEXT_CHANGED_WHILE_SHOP_INACTIVE'
    $failures++
}

if ($failures -gt 0) { Write-Output 'DIRECT_TEST_FAILED'; exit 1 }
Write-Output 'DIRECT_TEST_OK'
exit 0
