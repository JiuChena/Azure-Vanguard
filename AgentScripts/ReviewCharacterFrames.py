"""将 Unity 实机采集的原始帧裁成同尺度对照图，不调整色彩。"""
from pathlib import Path
from PIL import Image

target = Path("production/qa/evidence")


def contact(name, files, rect, columns):
    x, y, right, bottom = rect
    w, h = right-x, bottom-y
    rows = (len(files)+columns-1)//columns
    grid = Image.new("RGB", (w*columns, h*rows))
    for i, frame in enumerate(files):
        with Image.open(Path("Temp") / (frame+".png")) as src:
            if src.size != (1920, 1080):
                raise ValueError(f"请用 1920×1080 重新采集 {frame}")
            grid.paste(src.crop(rect), (i%columns*w, i//columns*h))
    grid.save(target / ("2027-01-02-"+name+".png"))


if __name__ == "__main__":
    import sys
    if sys.argv[1:] == ["SoldierAim"]:
        contact("SoldierAim", ["ARBefore3", "ARAfter3"], (540,290,1140,478), 1)
        sys.exit()
    if sys.argv[1:] == ["ReisaTriple"]:
        contact("ReisaTriple", [f"Triple167_{i}" for i in range(6)], (520,295,970,515), 3)
        sys.exit()
    if sys.argv[1:] == ["ReisaDelay"]:
        contact("ReisaDelay", [f"Attack167_{i}" for i in range(5)], (530,298,830,508), 5)
        sys.exit()
    contact("ReisaFaces", [f"FaceQA{i}" for i in (1,2,3,4,5,8,9,6,10)], (170,180,735,900), 3)
    contact("DrumLights", [f"Drum{phase}{i}" for phase in ("Before","Final") for i in (2,3,4,5)],
            (440,215,852,627), 4)
    contact("ShotComparison", ["GunReisa","HitReisa","GunNew","HitNew"], (500,275,1430,536), 1)
