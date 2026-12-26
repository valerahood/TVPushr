Add-Type -AssemblyName PresentationFramework
$sizes=16,20,24,32,40,48,64,96,128,256
$logo=[Windows.Markup.XamlReader]::Parse([IO.File]::ReadAllText("$PSScriptRoot\..\assets\Raccoon.xaml"))
$logo.Resources["outline"]=[Windows.Media.Brushes]::White
$images=foreach($size in $sizes){
    $logo.Measure([Windows.Size]::new($size,$size))
    $logo.Arrange([Windows.Rect]::new(0,0,$size,$size))
    $logo.UpdateLayout()
    $bmp=[Windows.Media.Imaging.RenderTargetBitmap]::new($size,$size,96,96,[Windows.Media.PixelFormats]::Pbgra32)
    $bmp.Render($logo)
    $png=[Windows.Media.Imaging.PngBitmapEncoder]::new()
    $png.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bmp))
    $stream=[IO.MemoryStream]::new()
    $png.Save($stream)
    ,$stream.ToArray()
    $stream.Dispose()
}
$writer=[IO.BinaryWriter]::new([IO.File]::Create("$PSScriptRoot\..\assets\TVPushr.ico"))
try{
    $writer.Write([int16]0)
    $writer.Write([int16]1)
    $writer.Write([int16]$sizes.Length)
    $offset=6+16*$sizes.Length
    for($i=0;$i -lt $sizes.Length;$i++){
        $d=$sizes[$i]%256
        $writer.Write([byte[]]@($d,$d,0,0,1,0,32,0))
        $writer.Write([int]$images[$i].Length)
        $writer.Write([int]$offset)
        $offset+=$images[$i].Length
    }
    foreach($bytes in $images){$writer.Write([byte[]]$bytes)}
}finally{$writer.Dispose()}
