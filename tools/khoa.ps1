# The key that signs updates. "tao" makes it (tao-khoa.cmd), "thu" tries it, "ky" signs MeoCung.exe into latest.txt (release.cmd).
param([ValidateSet('tao', 'thu', 'ky')][string]$do)
$ErrorActionPreference = 'Stop'
$source = Join-Path $PSScriptRoot '..\src\App\Updater.cs'
$key = Join-Path $env:USERPROFILE '.meocung\khoa-cap-nhat.xml'
$slot = 'PublicKey = "([^"]*)"'
$code = [IO.File]::ReadAllText($source)
if ([regex]::Matches($code, $slot).Count -ne 1) { throw 'Không thấy chỗ để khoá trong Updater.cs' }
$public = [regex]::Match($code, $slot).Groups[1].Value

function Open-Key { $r = New-Object Security.Cryptography.RSACryptoServiceProvider; $r.FromXmlString([IO.File]::ReadAllText($key)); $r }

# The second line of latest.txt, or nothing while there is no key yet. Checked the way the app does it: with what the source says.
function Get-Signature([string]$line) {
    if (!$public) { return '' }
    if (!(Test-Path $key)) { throw "Không thấy khoá $key. Chép bản dự phòng về đúng chỗ đó rồi làm lại nha." }
    $bytes = [Text.Encoding]::ASCII.GetBytes($line)
    $signature = (Open-Key).SignData($bytes, 'SHA256')
    $check = New-Object Security.Cryptography.RSACryptoServiceProvider
    $check.FromXmlString($public)
    if (!$check.VerifyData($bytes, 'SHA256', $signature)) { throw "Khoá $key không khớp với khoá trong Updater.cs. Tìm đúng bản dự phòng nha." }
    [Convert]::ToBase64String($signature) + "`n"
}

try {
    if ($do -eq 'tao') {
        # A new key locks out everybody who runs a version with the old one.
        if ($public -and !(Test-Path $key)) { throw "App đã có khoá rồi, nhưng máy này không có file $key. Chép bản dự phòng về đó, đừng tạo khoá mới." }
        if (Test-Path $key) { Write-Host 'Khoá có sẵn rồi, giữ nguyên.' }
        else {
            New-Item -ItemType Directory -Force (Split-Path $key) | Out-Null
            $bytes = [Text.Encoding]::ASCII.GetBytes((New-Object Security.Cryptography.RSACryptoServiceProvider 3072).ToXmlString($true))
            $file = [IO.File]::Open($key, 'CreateNew')
            try { $file.Write($bytes, 0, $bytes.Length) } finally { $file.Close() }
        }
        if (!$public) {
            $public = (Open-Key).ToXmlString($false)
            [IO.File]::WriteAllText($source, [regex]::Replace($code, $slot, "PublicKey = `"$public`""), (New-Object Text.UTF8Encoding $false))
        }
        Get-Signature 'x' | Out-Null
        Write-Host "Khoá bí mật nằm ở: $key"
        Write-Host 'Chép file đó ra USB hoặc chỗ cất riêng NGAY nha. Mất nó là mọi người phải tải lại app bằng tay.'
        Write-Host 'Đừng gửi nó cho ai, đừng bỏ vào thư mục của app. Khoá công khai đã nằm trong Updater.cs.'
    }
    elseif ($do -eq 'thu') { Get-Signature 'x' | Out-Null }
    else {
        $exe = Join-Path $PSScriptRoot '..\MeoCung.exe'
        $hash = (Get-FileHash $exe -Algorithm SHA256).Hash
        $latest = $hash + "`n" + (Get-Signature $hash)
        Compress-Archive -Force $exe (Join-Path $PSScriptRoot '..\MeoCung.zip')
        [IO.File]::WriteAllText((Join-Path $PSScriptRoot '..\latest.txt'), $latest)
    }
}
catch { Write-Host $_.Exception.Message -ForegroundColor Red; exit 1 }
