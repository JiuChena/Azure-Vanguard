"""在项目根目录运行，随后用 ExcelTableExporter 导出波次。"""
from pathlib import Path
import openpyxl

path = Path("Assets/Module/Battle/Excel/WaveTables.xlsx")
book = openpyxl.load_workbook(path)
changes = 0
for level in range(1, 11):
    sheet = book[f"Wave_LV_{level:04}"]
    columns = {cell.value: cell.column for cell in sheet[1]}
    for index in range(4, sheet.max_row + 1):
        point = sheet.cell(index, columns["enemyCreatePointId"]).value
        route = sheet.cell(index, columns["routeId"])
        # 两个出生口先各走一格，再并入中路。保留其他路线和全部波次参数。
        if point == "P2" and route.value == "R0001":
            route.value = "R0002"
            changes += 1
if changes:
    book.save(path)
print(f"Updated {changes} route bindings.")
