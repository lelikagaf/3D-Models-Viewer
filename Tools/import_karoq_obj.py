from __future__ import annotations

import sys
from collections import defaultdict
from pathlib import Path


Color = tuple[float, float, float]

# Photo-derived base coat, intensified toward a cleaner blue at the user's request.
BODY_BLUE: Color = (0.090, 0.290, 0.820)
BODY_DARK: Color = (0.012, 0.055, 0.120)
GLASS: Color = (0.340, 0.360, 0.380)
BLACK: Color = (0.010, 0.012, 0.014)
DARK_METAL: Color = (0.105, 0.115, 0.125)
SILVER: Color = (0.62, 0.66, 0.70)
CHROME: Color = (0.86, 0.89, 0.92)
HEADLIGHT: Color = (0.78, 0.88, 0.96)
TAIL_LIGHT: Color = (0.68, 0.018, 0.026)
PLATE: Color = (0.88, 0.89, 0.90)


OBJECT_COLORS: dict[str, Color] = {
    "rear_lights": TAIL_LIGHT,
    "brake_system": DARK_METAL,
    "headlights": HEADLIGHT,
    "wipers": BLACK,
    "logo": CHROME,
    "interior": (0.035, 0.038, 0.042),
    "plate": PLATE,
    "left_front_rim": SILVER,
    "left_rear_rim": SILVER,
    "right_front_rim": SILVER,
    "right_rear_rim": SILVER,
    "left_front_tire": BLACK,
    "left_rear_tire": BLACK,
    "right_front_tire": BLACK,
    "right_rear_tire": BLACK,
    "roof_rails": CHROME,
    "bottom": BLACK,
    "windshield": GLASS,
    "radiator": BLACK,
    "radiator_grille": (0.020, 0.024, 0.028),
}


GLASS_COMPONENT_OBJECTS = {
    "front_left_door",
    "front_right_door",
    "rear_left_door",
    "rear_right_door",
    "body_sides",
    "trunk_lid",
    "windshield",
}


def color_for(object_name: str) -> Color:
    if object_name in OBJECT_COLORS:
        return OBJECT_COLORS[object_name]
    if object_name in {"front_arches", "body_sides"}:
        return BODY_DARK if object_name == "front_arches" else BODY_BLUE
    return BODY_BLUE


def convert_face(line: str) -> str:
    converted: list[str] = []
    for token in line.split()[1:]:
        fields = token.split("/")
        position_index = fields[0]
        normal_index = fields[2] if len(fields) >= 3 and fields[2] else ""
        converted.append(
            f"{position_index}//{normal_index}" if normal_index else position_index
        )
    return "f " + " ".join(converted)


def position_index(token: str, vertex_count: int) -> int:
    value = int(token.split("/", 1)[0])
    return value - 1 if value > 0 else vertex_count + value


def is_glass_component(
    object_name: str,
    vertices: set[int],
    positions: list[tuple[float, float, float]],
) -> bool:
    if object_name == "windshield":
        return True

    xs = [positions[index][0] for index in vertices]
    ys = [positions[index][1] for index in vertices]
    zs = [positions[index][2] for index in vertices]
    min_x, max_x = min(xs), max(xs)
    min_y, max_y = min(ys), max(ys)
    min_z, max_z = min(zs), max(zs)
    span_x = max_x - min_x
    span_y = max_y - min_y
    span_z = max_z - min_z

    if object_name in {
        "front_left_door",
        "front_right_door",
        "rear_left_door",
        "rear_right_door",
    }:
        return (
            span_x > 700.0
            and span_y > 300.0
            and span_z < 300.0
            and min_y > 250.0
            and max_y > 650.0
        )

    if object_name == "body_sides":
        return (
            min_x > 1000.0
            and span_x > 450.0
            and span_y > 250.0
            and min_y > 300.0
            and min_z * max_z > 0.0
        )

    if object_name == "trunk_lid":
        return (
            min_x > 1600.0
            and span_x > 400.0
            and span_y > 250.0
            and span_z > 1100.0
            and min_y > 300.0
        )

    return False


def is_front_fender_component(
    vertices: set[int],
    positions: list[tuple[float, float, float]],
) -> bool:
    xs = [positions[index][0] for index in vertices]
    ys = [positions[index][1] for index in vertices]
    return max(xs) - min(xs) > 900.0 and max(ys) - min(ys) > 500.0


def find_classified_vertices(source: Path) -> tuple[set[int], set[int]]:
    positions: list[tuple[float, float, float]] = []
    faces_by_object: dict[str, list[tuple[int, ...]]] = defaultdict(list)
    current_object = "body"

    with source.open("r", encoding="ascii", errors="strict") as input_file:
        for raw_line in input_file:
            line = raw_line.strip()
            if line.startswith("# object "):
                current_object = line[9:].strip()
            elif line.startswith("v "):
                fields = line.split()
                positions.append((float(fields[1]), float(fields[2]), float(fields[3])))
            elif line.startswith("f ") and (
                current_object in GLASS_COMPONENT_OBJECTS
                or current_object == "front_arches"
            ):
                faces_by_object[current_object].append(
                    tuple(position_index(token, len(positions)) for token in line.split()[1:])
                )

    glass_vertices: set[int] = set()
    front_fender_vertices: set[int] = set()
    for object_name, faces in faces_by_object.items():
        parent: dict[int, int] = {}
        component_size: dict[int, int] = {}

        def find(index: int) -> int:
            parent.setdefault(index, index)
            component_size.setdefault(index, 1)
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

        for face in faces:
            for index in face[1:]:
                union(face[0], index)

        components: dict[int, set[int]] = defaultdict(set)
        for face in faces:
            components[find(face[0])].update(face)

        for vertices in components.values():
            if object_name == "front_arches":
                if is_front_fender_component(vertices, positions):
                    front_fender_vertices.update(vertices)
            elif is_glass_component(object_name, vertices, positions):
                glass_vertices.update(vertices)

    return glass_vertices, front_fender_vertices


def convert(source: Path, destination: Path) -> tuple[int, int, int, int, int]:
    glass_vertices, front_fender_vertices = find_classified_vertices(source)
    current_object = "body"
    vertex_count = 0
    normal_count = 0
    triangle_count = 0

    destination.parent.mkdir(parents=True, exist_ok=True)
    with source.open("r", encoding="ascii", errors="strict") as input_file, destination.open(
        "w", encoding="ascii", newline="\n"
    ) as output_file:
        output_file.write("# Skoda Karoq 2018 imported from the user's purchased OBJ asset.\n")
        output_file.write("# Geometry and normals are preserved; object colors are assigned for OpenTK.\n")

        for raw_line in input_file:
            line = raw_line.strip()
            if line.startswith("# object "):
                current_object = line[9:].strip()
                output_file.write(f"o {current_object}\n")
            elif line.startswith("v "):
                fields = line.split()
                if vertex_count in glass_vertices:
                    color = GLASS
                elif vertex_count in front_fender_vertices:
                    color = BODY_BLUE
                else:
                    color = color_for(current_object)
                red, green, blue = color
                output_file.write(
                    f"v {fields[1]} {fields[2]} {fields[3]} "
                    f"{red:.5f} {green:.5f} {blue:.5f}\n"
                )
                vertex_count += 1
            elif line.startswith("vn "):
                output_file.write(line + "\n")
                normal_count += 1
            elif line.startswith("f "):
                output_file.write(convert_face(line) + "\n")
                triangle_count += max(0, len(line.split()) - 3)

    return (
        vertex_count,
        normal_count,
        triangle_count,
        len(glass_vertices),
        len(front_fender_vertices),
    )


def main() -> None:
    if len(sys.argv) != 2:
        raise SystemExit("Usage: import_karoq_obj.py <source.obj>")

    source = Path(sys.argv[1]).resolve()
    if not source.is_file():
        raise SystemExit(f"Source OBJ does not exist: {source}")

    project_root = Path(__file__).resolve().parents[1]
    destination = project_root / "Models" / "skoda_karoq_2018.obj"
    vertices, normals, triangles, glass_vertices, front_fender_vertices = convert(
        source, destination
    )
    print(f"Wrote {destination}")
    print(f"Vertices: {vertices:,}")
    print(f"Normals: {normals:,}")
    print(f"Triangles after triangulation: {triangles:,}")
    print(f"Glass vertices: {glass_vertices:,}")
    print(f"Painted front-fender vertices: {front_fender_vertices:,}")


if __name__ == "__main__":
    main()
