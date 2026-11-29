$pipe = [System.IO.Pipes.NamedPipeClientStream]::new(
    '.',
    'BidoofAgentNotify',
    [System.IO.Pipes.PipeDirection]::Out)
$writer = $null

try {
    $pipe.Connect(500)
    $writer = [System.IO.StreamWriter]::new($pipe)
    $writer.AutoFlush = $true
    $writer.WriteLine('NOTIFY')
}
catch [System.TimeoutException] {
}
catch [System.IO.IOException] {
}
finally {
    if ($null -ne $writer) {
        $writer.Dispose()
    }
    else {
        $pipe.Dispose()
    }
}
