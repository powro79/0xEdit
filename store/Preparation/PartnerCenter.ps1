# Preserve the original table, including fields outside the editor's control.
# Neither the archived JSON nor a made-up field ID is an import template.
function Read-PartnerCsv($Path) {
    $file = (Resolve-Path -LiteralPath $Path).Path
    $leaf = [IO.Path]::GetFileName($file)
    if ($leaf -match '^listingData-([A-Z0-9]+)-' -and $Matches[1] -ne $ms.productId) {
        throw 'The Partner Center filename belongs to a different product.'
    }
    # TextFieldParser drops blank lines inside quoted descriptions. Match one
    # entire CSV cell at a time, retaining the exact original LF or CRLF bytes.
    $text=[Text.UTF8Encoding]::new($false,$true).GetString([IO.File]::ReadAllBytes($file)).TrimStart([char]0xFEFF)
    $cell=[regex]'\G(?:"(?<quoted>(?>[^"]+|"")*)"|(?<plain>[^",\r\n]*))(?<end>,|\r\n|\n|\z)'
    $pos=0
    $rows = [Collections.Generic.List[string[]]]::new()
    $byField = @{}
    $columns = @{}
    $listings = @{}
    while ($pos -lt $text.Length) {
        $cells=[Collections.Generic.List[string]]::new()
        do {
            $match=$cell.Match($text,$pos)
            if (!$match.Success) { throw "Malformed CSV at offset $pos." }
            $pos+=$match.Length
            $value=$match.Groups['plain'].Value
            if ($match.Groups['quoted'].Success) { $value=$match.Groups['quoted'].Value.Replace('""','"') }
            $cells.Add($value)
        } while ($match.Groups['end'].Value -eq ',')
        if ($cells.Count -gt 1 -or $cells[0]) { $rows.Add($cells.ToArray()) }
    }
    if ($rows.Count -lt 2) { throw 'Empty Partner Center export.' }
    $header=$rows[0]
    $rows.RemoveAt(0)
    if ($header.Length -lt 4 -or ($header[0..3] -join ',') -ne 'Field,ID,Type,default') {
        throw 'Expected the Partner Center Field, ID, Type and default header.'
    }
    for ($c=4; $c -lt $header.Length; $c++) {
        $code=$header[$c]
        if ($code -notmatch '\A[a-z]{2,3}(-[a-z0-9]{2,8})*\z' -or $columns.ContainsKey($code)) {
            throw 'Invalid or duplicate language column.'
        }
        $columns[$code]=$c
        $listings[$code]=@{}
    }
    foreach ($row in $rows) {
        $name=$row[0]
        if ($row.Length -ne $header.Length -or !$name -or $byField.ContainsKey($name)) {
            throw "Invalid or duplicate Partner Center row."
        }
        if ($name -eq 'Title') {
            foreach ($title in $row[3..($row.Length-1)]) {
                if ($title -and $title -cne $product.name) { throw 'Partner Center title does not match 0xEdit.' }
            }
        }
        $byField[$name]=$row
        if ($name -notmatch '^(Title|Description|ShortDescription|ReleaseNotes|(Feature|SearchTerm|DesktopScreenshot(Caption)?)\d+)$') { continue }
        foreach ($code in $columns.Keys) {
            $value = $row[$columns[$code]]
            if (!$value) { $value=$row[3] }
            if ($name -match '^DesktopScreenshot\d+$' -and $value) { $value='Remote image' }
            $listings[$code][$name]=$value
        }
    }
    if (!$byField.Title -or !$byField.Description -or !$byField.DesktopScreenshot1) {
        throw 'Incomplete Partner Center app listing template.'
    }
    [pscustomobject]@{ Header=$header; Rows=$rows; Fields=$byField; Columns=$columns; Listings=$listings; Selected=@() }
}

function Set-PartnerCells($Table,$Entries,$Confirmed) {
    $add = @()
    foreach ($code in $Confirmed) {
        if (!$code) { continue }
        if ($code -notin $Entries.code -or $Table.Columns.ContainsKey($code) -or $code -in $add) {
            throw "Confirm only missing, selected, eligible Store codes. Check '$code'."
        }
        $add += $code
    }
    if ($add.Count) {
        $Table.Header = [string[]]($Table.Header + $add)
        foreach ($code in $add) { $Table.Columns[$code]=[array]::IndexOf($Table.Header,$code) }
        for ($i=0; $i -lt $Table.Rows.Count; $i++) {
            $row = [string[]]($Table.Rows[$i] + (@('') * $add.Count))
            $Table.Rows[$i]=$row
            $Table.Fields[$row[0]]=$row
        }
        $notes.Add("New columns inherit any unmanaged defaults. Check defaults and trailers: $($add -join ', ').")
    }
    foreach ($entry in $Entries) {
        if (!$Table.Columns.ContainsKey($entry.code)) {
            $notes.Add("Manual only: missing unconfirmed Store column $($entry.code).")
            continue
        }
        $col = $Table.Columns[$entry.code]
        $Table.Selected += $Table.Header[$col]
        foreach ($key in $entry.store.Keys) {
            $row=$Table.Fields[$key]
            if (!$row) { throw "Missing field $key. Use a complete Partner Center export." }
            if (!$row[1] -or !$row[2]) { throw "Missing Partner Center ID or Type for $key." }
            $value=$entry.store[$key]
            if ($key -match '^DesktopScreenshot\d+$') { $value='PartnerCenter/'+$value }
            $row[$col]=$value
        }
        # Extra terms cannot be silently cleared or inherited past the Store limit.
        $terms = @(foreach ($n in 1..7) {
            $row=$Table.Fields["SearchTerm$n"]
            if ($row) { if ($row[$col]) { $row[$col] } elseif ($row[3]) { $row[3] } }
        })
        if (($terms -join ' ' -split '\s+').Count -gt 21 -or
            @($terms | Select-Object -Unique).Count -ne $terms.Count) {
            throw "Review retained keywords in $($entry.code) before merging."
        }
    }
    if (!$Table.Selected.Count) { $notes.Add('No eligible CSV columns selected. No import folder generated.') }
}

function Write-PartnerFolder($Table,$Entries) {
    if (!$Table.Selected.Count) { return }
    $target = "$dir\PartnerCenter"
    foreach ($entry in $Entries) {
        if ($entry.code -notin $Table.Selected) { continue }
        foreach ($key in $entry.store.Keys) {
            if ($key -match '^DesktopScreenshot\d+$') { Copy-Media $target $entry.store[$key] }
        }
    }
    $output=[Text.StringBuilder]::new()
    foreach ($row in (@(,$Table.Header) + $Table.Rows.ToArray())) {
        $cells = foreach ($cell in $row) { '"' + $cell.Replace('"','""') + '"' }
        [void]$output.AppendLine(($cells -join ','))
    }
    [IO.File]::WriteAllText("$target\listings.csv",$output.ToString(),[Text.UTF8Encoding]::new($true))
}
