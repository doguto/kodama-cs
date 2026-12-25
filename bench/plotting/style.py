import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt

INK = "#191919"
SECONDARY_INK = "#666666"
GRID = "#e7e7e7"
AXIS = "#c2c2c2"

# hashsalt と save の Date で、同じ数値なら同じ SVG になるようにする
plt.rcParams.update({"font.family": "DejaVu Sans", "font.size": 11, "svg.fonttype": "none", "svg.hashsalt": "kodama"})


def format_nanoseconds(nanoseconds: float) -> str:
    if nanoseconds >= 1_000_000:
        return f"{nanoseconds / 1_000_000:.1f} ms"
    if nanoseconds >= 1000:
        return f"{nanoseconds / 1000:.1f} μs"
    return f"{int(nanoseconds + 0.5)} ns" if nanoseconds >= 10 else f"{nanoseconds:.1f} ns"


def style_axes(axes) -> None:
    axes.grid(axis="y", color=GRID, lw=1)
    axes.set_axisbelow(True)
    for side in ("top", "right", "left"):
        axes.spines[side].set_visible(False)
    axes.spines["bottom"].set_color(AXIS)


def save(figure, destination: str) -> None:
    figure.savefig(destination, metadata={"Date": None})
    plt.close(figure)
    print("wrote", destination)
