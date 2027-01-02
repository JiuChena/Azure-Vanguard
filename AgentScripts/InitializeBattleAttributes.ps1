# 一次性迁移。首版之后直接维护 Excel，防止重跑覆盖调平结果。
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path 'Assets/Module').Path
$matrix = Join-Path $root 'Battle/Excel/BattleAttributeTable.xlsx'
if (Test-Path -LiteralPath $matrix) { throw '攻防表已存在，请直接修改工作簿。' }

function Format-BattleSheet($sheet) {
    $range = $sheet.UsedRange
    $range.HorizontalAlignment = -4131
    $range.Borders.LineStyle = 1
    $range.Borders.Weight = 2
    $null = $range.Columns.AutoFit()
    $null = $range.Rows.AutoFit()
}

$units = @{
    CH0221 = 'Piercing','General'
    CH0209 = 'Special','Special'
    CH0167 = 'Explosive','BlastProof'
    EN_Solider_AR_0001 = 'Normal','Heavy'
}
$excel = New-Object -ComObject Excel.Application
$excel.DisplayAlerts = $false
try {
    $books = foreach ($kind in 'Character','Enemy') {
        $book = $excel.Workbooks.Open((Join-Path $root "Unit/$kind/Excel/${kind}Table.xlsx"))
        if ($book.ReadOnly) { throw "只读工作簿 $kind" }
        $sheet = $book.Worksheets.Item(1)
        if ($sheet.Rows.Item(1).Find('attackAttribute') -or $sheet.Rows.Item(1).Find('armorAttribute')) {
            throw "已有属性列 $kind"
        }
        $col = $sheet.UsedRange.Columns.Count + 1
        $sheet.Cells.Item(1,$col).Value2 = 'attackAttribute'
        $sheet.Cells.Item(1,($col+1)).Value2 = 'armorAttribute'
        $sheet.Cells.Item(2,$col).Value2 = 'string'
        $sheet.Cells.Item(2,($col+1)).Value2 = 'string'
        $sheet.Cells.Item(3,$col).Value2 = '攻击属性，取攻防表列名'
        $sheet.Cells.Item(3,($col+1)).Value2 = '护甲属性，取攻防表主键'
        for ($i=4; $i -le $sheet.UsedRange.Rows.Count; $i++) {
            $id = $sheet.Cells.Item($i,1).Value2
            if (!$units.ContainsKey($id)) { throw "未配置单位 $id" }
            $sheet.Cells.Item($i,$col).Value2 = $units[$id][0]
            $sheet.Cells.Item($i,($col+1)).Value2 = $units[$id][1]
        }
        Format-BattleSheet $sheet
        $book
    }
    $table = $excel.Workbooks.Add(-4167)
    $sheet = $table.Worksheets.Item(1)
    $sheet.Name = 'BattleAttributeTable'
    $rows = @(
        @('armorAttribute','#armorName','Normal','Piercing','Special','Explosive'),
        @('string','string','float','float','float','float'),
        @('护甲 ID','护甲 / 攻击','普通','贯穿','特殊','爆炸'),
        @('General','一般护甲',1.00,1.20,1.10,1.10),
        @('Heavy','重装甲',0.90,0.60,1.20,0.85),
        @('Special','特殊装甲',0.95,1.10,0.60,1.20),
        @('BlastProof','防爆装甲',0.95,0.85,0.85,0.60)
    )
    for ($i=0; $i -lt $rows.Count; $i++) {
        for ($j=0; $j -lt $rows[$i].Count; $j++) {
            $cell = $sheet.Cells.Item(($i+1),($j+1))
            $cell.Value2 = [string]$rows[$i][$j]
            if ($i -ge 3 -and $j -ge 2 -and $cell.Value2 -isnot [double]) {
                throw "倍率未保存为数值 $i,$j"
            }
        }
    }
    $sheet.Range('A1:F2').Interior.Color = 0xF3ECE6
    $sheet.Range('A3:F3').Interior.Color = 0x674624
    $sheet.Range('A3:F3').Font.Color = 0xFFFFFF
    $sheet.Range('D3').Font.Color = 0x55DDFF
    $sheet.Range('E3').Font.Color = 0xFFCF80
    $sheet.Range('F3').Font.Color = 0x9999FF
    $sheet.Range('A3:F3').Font.Bold = $true
    $sheet.Range('A4:B7').Interior.Color = 0xF6F2DF
    $sheet.Range('C4:F7').NumberFormat = '0.00"×"'
    $sheet.Range('C4:F7').Font.Size = 13
    $sheet.Range('C4:F7').Font.Bold = $true
    $sheet.Range('C4:F7').Font.Color = 0x793D17
    $sheet.Range('C5:F5,C7:F7').Interior.Color = 0xFBF7F3
    $sheet.Range('A1:F7').Borders.Color = 0xCCBBAA
    $excel.ActiveWindow.Zoom = 130
    Format-BattleSheet $sheet
    $table.SaveAs($matrix,51)
    foreach ($book in $books) { $book.Save() }
} finally {
    while ($excel.Workbooks.Count -gt 0) { $excel.Workbooks.Item(1).Close($false) }
    $excel.Quit()
}
