from __future__ import annotations

import sys
from array import array
from collections import Counter
from dataclasses import dataclass
from pathlib import Path


Color = tuple[float, float, float]

BODY_BLUE: Color = (0.035, 0.125, 0.470)
GLASS: Color = (0.160, 0.180, 0.200)
BLACK: Color = (0.010, 0.012, 0.014)
INTERIOR: Color = (0.220, 0.080, 0.025)
SILVER: Color = (0.580, 0.620, 0.660)
CHROME: Color = (0.840, 0.870, 0.900)
HEADLIGHT: Color = (0.780, 0.870, 0.960)
TAIL_LIGHT: Color = (0.680, 0.015, 0.022)
BRAKE_RED: Color = (0.480, 0.018, 0.018)

COMPONENT_OBJECTS = {
    "mazda_6_body",
    "mazda_6_wheels_fl",
    "mazda_6_wheels_fr",
    "mazda_6_wheels_rl",
    "mazda_6_wheels_rr",
}


@dataclass
class Bounds:
    object_name: str
    count: int = 0
    min_x: float = float("inf")
    max_x: float = float("-inf")
    min_y: float = float("inf")
    max_y: float = float("-inf")
    min_z: float = float("inf")
    max_z: float = float("-inf")

    def add(self, x: float, y: float, z: float) -> None:
        self.count += 1
        self.min_x = min(self.min_x, x)
        self.max_x = max(self.max_x, x)
        self.min_y = min(self.min_y, y)
        self.max_y = max(self.max_y, y)
        self.min_z = min(self.min_z, z)
        self.max_z = max(self.max_z, z)

    @property
    def span_x(self) -> float:
        return self.max_x - self.min_x

    @property
    def span_y(self) -> float:
        return self.max_y - self.min_y

    @property
    def span_z(self) -> float:
        return self.max_z - self.min_z

    @property
    def center_x(self) -> float:
        return (self.min_x + self.max_x) * 0.5

    @property
    def on_one_side(self) -> bool:
        return self.min_x > 0.0 or self.max_x < 0.0


def position_index(token: str, vertex_count: int) -> int:
    value = int(token.split("/", 1)[0])
    return value - 1 if value > 0 else vertex_count + value


def classify_body(bounds: Bounds) -> tuple[str, Color]:
    front_glass = (
        bounds.span_x > 1300.0
        and bounds.min_y > 1100.0
        and bounds.max_y > 1450.0
        and bounds.min_z < -1100.0
        and bounds.max_z < -250.0
    )
    rear_glass = (
        bounds.span_x > 1100.0
        and bounds.min_y > 1250.0
        and bounds.max_y > 1500.0
        and bounds.min_z > 900.0
        and bounds.max_z < 2000.0
    )
    side_glass = (
        bounds.on_one_side
        and abs(bounds.center_x) > 650.0
        and bounds.min_y > 1140.0
        and bounds.max_y > 1450.0
        and bounds.span_y > 200.0
        and bounds.min_z > -850.0
        and bounds.max_z < 1200.0
    )
    if front_glass or rear_glass or side_glass:
        return "glass", GLASS

    headlight = (
        bounds.on_one_side
        and abs(bounds.center_x) > 500.0
        and bounds.min_y > 800.0
        and bounds.max_y < 1050.0
        and bounds.min_z < -1800.0
        and bounds.max_z < -1750.0
    )
    if headlight:
        return "headlight", HEADLIGHT

    tail_light = (
        bounds.on_one_side
        and abs(bounds.center_x) > 300.0
        and bounds.min_y > 1000.0
        and bounds.max_y < 1250.0
        and bounds.min_z > 1800.0
    )
    if tail_light:
        return "tail_light", TAIL_LIGHT

    window_chrome = (
        bounds.on_one_side
        and bounds.min_y > 1500.0
        and bounds.max_y < 1650.0
        and bounds.span_x < 120.0
        and bounds.span_z > 1000.0
    )
    if window_chrome:
        return "chrome", CHROME

    front_badge = (
        abs(bounds.center_x) < 200.0
        and bounds.max_z < -2350.0
        and bounds.min_y > 700.0
        and bounds.max_y < 950.0
        and bounds.span_x < 350.0
    )
    if front_badge:
        return "chrome", CHROME

    exhaust = (
        bounds.on_one_side
        and bounds.min_z > 1900.0
        and bounds.max_y < 650.0
        and bounds.span_x < 400.0
        and bounds.span_y < 200.0
    )
    if exhaust:
        return "chrome", CHROME

    front_grille = (
        bounds.max_z < -2140.0
        and bounds.min_y > 430.0
        and bounds.max_y < 1050.0
        and bounds.span_x > 450.0
    )
    underbody = bounds.span_z > 3500.0 and bounds.max_y < 1000.0
    rear_lower_trim = (
        bounds.min_z > 1700.0
        and bounds.max_y < 650.0
        and bounds.span_x > 500.0
    )
    windshield_cowl = (
        bounds.span_x > 1200.0
        and bounds.min_y > 1050.0
        and bounds.max_y < 1250.0
        and bounds.min_z < -1200.0
        and bounds.max_z < -900.0
    )
    if front_grille or underbody or rear_lower_trim or windshield_cowl:
        return "black_trim", BLACK

    return "body_blue", BODY_BLUE


def object_color(object_name: str) -> tuple[str, Color]:
    if object_name == "mazda_6_interior":
        return "interior", INTERIOR
    if object_name.startswith("mazda_6_brake"):
        return "brake", BRAKE_RED
    return "body_blue", BODY_BLUE


def analyze_components(
    source: Path,
) -> tuple[array, dict[int, Color], Counter[str]]:
    xs = array("f")
    ys = array("f")
    zs = array("f")
    parent = array("i")
    component_size = array("i")
    object_ranges: list[tuple[str, int, int]] = []
    current_object = "body"
    current_start = 0

    def find(index: int) -> int:
        while parent[index] != index:
            parent[index] = parent[parent[index]]
            index = parent[index]
        return index

    def union(left: int, right: int) -> None:
        left_root = find(left)
        right_root = find(right)
        if left_root == right_root:
            return
        if component_size[left_root] < component_size[right_root]:
            left_root, right_root = right_root, left_root
        parent[right_root] = left_root
        component_size[left_root] += component_size[right_root]

    with source.open("r", encoding="ascii", errors="strict") as input_file:
        for raw_line in input_file:
            line = raw_line.strip()
            if line.startswith("# object "):
                object_ranges.append((current_object, current_start, len(xs)))
                current_object = line[9:].strip()
                current_start = len(xs)
            elif line.startswith("v "):
                fields = line.split()
                index = len(xs)
                xs.append(float(fields[1]))
                ys.append(float(fields[2]))
                zs.append(float(fields[3]))
                if current_object in COMPONENT_OBJECTS:
                    parent.append(index)
                    component_size.append(1)
                else:
                    parent.append(-1)
                    component_size.append(0)
            elif line.startswith("f ") and current_object in COMPONENT_OBJECTS:
                indices = [
                    position_index(token, len(xs)) for token in line.split()[1:]
                ]
                for index in indices[1:]:
                    union(indices[0], index)

    object_ranges.append((current_object, current_start, len(xs)))
    for index in range(len(parent)):
        if parent[index] >= 0:
            parent[index] = find(index)

    bounds_by_root: dict[int, Bounds] = {}
    for object_name, start, end in object_ranges:
        if object_name not in COMPONENT_OBJECTS:
            continue
        for index in range(start, end):
            root = parent[index]
            bounds = bounds_by_root.get(root)
            if bounds is None:
                bounds = Bounds(object_name)
                bounds_by_root[root] = bounds
            bounds.add(xs[index], ys[index], zs[index])

    colors_by_root: dict[int, Color] = {}
    color_counts: Counter[str] = Counter()
    for root, bounds in bounds_by_root.items():
        if bounds.object_name == "mazda_6_body":
            label, color = classify_body(bounds)
        else:
            diameter = max(bounds.span_y, bounds.span_z)
            if diameter > 620.0:
                label, color = "tire", BLACK
            else:
                label, color = "wheel", SILVER
        colors_by_root[root] = color
        color_counts[label] += bounds.count

    return parent, colors_by_root, color_counts


def convert_face(line: str) -> str:
    converted: list[str] = []
    for token in line.split()[1:]:
        fields = token.split("/")
        position = fields[0]
        normal = fields[2] if len(fields) >= 3 and fields[2] else ""
        converted.append(f"{position}//{normal}" if normal else position)
    return "f " + " ".join(converted)


def convert(source: Path, destination: Path) -> tuple[int, int, int, Counter[str]]:
    parent, colors_by_root, color_counts = analyze_components(source)
    current_object = "body"
    vertex_count = 0
    normal_count = 0
    triangle_count = 0

    destination.parent.mkdir(parents=True, exist_ok=True)
    with source.open("r", encoding="ascii", errors="strict") as input_file, destination.open(
        "w", encoding="ascii", newline="\n"
    ) as output_file:
        output_file.write("# Mazda 6 imported from the user's purchased OBJ asset.\n")
        output_file.write("# Geometry and normals are preserved; semantic colors are assigned for OpenTK.\n")

        for raw_line in input_file:
            line = raw_line.strip()
            if line.startswith("# object "):
                current_object = line[9:].strip()
                output_file.write(f"o {current_object}\n")
            elif line.startswith("v "):
                fields = line.split()
                root = parent[vertex_count]
                if root >= 0:
                    color = colors_by_root[root]
                else:
                    label, color = object_color(current_object)
                    color_counts[label] += 1
                output_file.write(
                    f"v {fields[1]} {fields[2]} {fields[3]} "
                    f"{color[0]:.5f} {color[1]:.5f} {color[2]:.5f}\n"
                )
                vertex_count += 1
            elif line.startswith("vn "):
                output_file.write(line + "\n")
                normal_count += 1
            elif line.startswith("f "):
                output_file.write(convert_face(line) + "\n")
                triangle_count += max(0, len(line.split()) - 3)

    return vertex_count, normal_count, triangle_count, color_counts


def main() -> None:
    if len(sys.argv) != 2:
        raise SystemExit("Usage: import_mazda6_obj.py <source.obj>")

    source = Path(sys.argv[1]).resolve()
    if not source.is_file():
        raise SystemExit(f"Source OBJ does not exist: {source}")

    project_root = Path(__file__).resolve().parents[1]
    destination = project_root / "Models" / "mazda_6.obj"
    vertices, normals, triangles, color_counts = convert(source, destination)
    print(f"Wrote {destination}")
    print(f"Vertices: {vertices:,}")
    print(f"Normals: {normals:,}")
    print(f"Triangles after triangulation: {triangles:,}")
    for label, count in sorted(color_counts.items()):
        print(f"{label}: {count:,} vertices")


if __name__ == "__main__":
    main()
