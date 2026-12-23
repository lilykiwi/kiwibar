param($name)
$t=[Convert]::ToBase64String([IO.File]::ReadAllBytes("$PWD\$name.jpg"))
$n=[math]::Ceiling($t.Length/4000)
Write-Output "$name has $n chunks"
for($i=0;$i -lt [math]::Min($n,10);$i++){ Write-Output "::notice title=$name-$i-$n::$($t.Substring($i*4000,[math]::Min(4000,$t.Length-$i*4000)))" }
