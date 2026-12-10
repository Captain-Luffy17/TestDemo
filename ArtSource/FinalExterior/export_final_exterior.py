"""Run in Blender with `blender FinalExterior.blend -b -P export_final_exterior.py`."""
import struct
from pathlib import Path

import bpy
from mathutils import noise

PROJECT = Path(__file__).resolve().parents[2]
DESTINATION = PROJECT / 'Assets/FinalExterior/ReservoirGeometry.bytes'
TERRAIN_BLEND = 'Reservoir surface blend'
ADJACENT_MOUNTAIN = {'Cliff with angled shale strata', 'Back of ridge behind the three platforms'}
PALETTE = {
    'Weathered cast concrete': ((104,106,116),3),
    'Pale fascia concrete': ((133,133,143),3),
    'Damp concrete and seams': ((67,72,85),3),
    'Old blue-grey steel': ((42,47,64),4),
    'Oxidized iron': ((60,53,63),4),
    'Deep inset and black steel': ((30,36,51),4),
    'Cliff shale': ((92,93,109),2),
    'Reservoir silt': ((100,99,114),2),
    'Dry sediment and gravel': ((109,106,118),5),
    'Weathered service asphalt': ((58,65,81),5),
    'Sparse dry scrub': ((76,75,82),5),
    'Mineral high-water bands': ((148,137,143),3),
    'Faded ochre marking': ((129,111,99),5),
    'Muted silver runoff reflecting the sky': ((139,153,190),1),
    'Single amber light at the exit': ((255,194,125),0),
    'Dark tidal silt': ((77,80,104),2),
    'Water tower cast concrete': ((93,98,115),3),
    'Faded painted inspection number': ((173,155,126),5),
    'Dry reed stalk': ((99,82,75),5),
}

DETAIL_GROUPS = {
    '04 Service road and aqueduct': {
        'Continuous road deck above the terrain': 'Exterior detail - asphalt',
        'Contoured gravel shoulders': 'Exterior detail - road shoulder',
    },
    '05 Intake tower and service bridge': {
        'Takeoff concrete foundation': 'Exterior detail - concrete',
        'Main intake shaft': 'Exterior detail - concrete',
        'Bridge masonry abutment': 'Exterior detail - concrete',
        'Bridge approach slab': 'Exterior detail - concrete',
    },
}

ROAD_DETAIL_PREFIXES = {
    'Exposed supply main': 'Exterior detail - pipe steel',
    'Pipe coupler': 'Exterior detail - pipe steel',
    'Pipe saddle support': 'Exterior detail - concrete',
}


def color(name, position):
    base, kind = PALETTE[name]
    variation = noise.noise(position * (.054 if kind == 2 else .31))
    scale = .96 + variation*.15
    return (*(min(255, max(0, round(c * scale))) for c in base), kind)


def export():
    dependency_graph = bpy.context.evaluated_depsgraph_get()
    groups = {}
    for collection in sorted(bpy.context.scene.collection.children, key=lambda item: item.name):
        objects = sorted((obj for obj in collection.objects if obj.type == 'MESH' and not obj.hide_render and not obj.get("exclude_game_mesh")), key=lambda obj: obj.name)
        overrides = DETAIL_GROUPS.get(collection.name, {})
        for obj in objects:
            label = overrides.get(obj.name, collection.name)
            if collection.name == '04 Service road and aqueduct':
                label = ROAD_DETAIL_PREFIXES.get(obj.name.split('.')[0], label)
            evaluated = obj.evaluated_get(dependency_graph)
            mesh = evaluated.to_mesh()
            try:
                blend = mesh.color_attributes.get(TERRAIN_BLEND)
                if blend and obj.name in ADJACENT_MOUNTAIN:
                    label = 'Exterior detail - adjacent mountain'
                elif blend and label == '01 Reservoir terrain':
                    label = 'Exterior detail - reservoir terrain'
                elif blend and label == '06 Eroded ground and loose shale':
                    label = 'Exterior detail - shale fragments'
                payload = groups.setdefault(label, bytearray())
                mesh.calc_loop_triangles()
                matrix = obj.matrix_world
                normals = matrix.to_3x3().inverted_safe().transposed()
                for triangle in mesh.loop_triangles:
                    material = mesh.materials[triangle.material_index]
                    for loop_index in triangle.loops:
                        vertex_index = mesh.loops[loop_index].vertex_index
                        position = matrix @ mesh.vertices[vertex_index].co
                        normal = (normals @ mesh.corner_normals[loop_index].vector).normalized()
                        rgba = (tuple(round(255 * component) for component in blend.data[vertex_index].color)
                                if blend else color(material.name, position))
                        payload.extend(struct.pack('<6f4B', position.x, position.z, -position.y, normal.x, normal.z, -normal.y, *rgba))
            finally:
                evaluated.to_mesh_clear()
    groups = {label: data for label, data in groups.items() if data}
    with DESTINATION.open('wb') as stream:
        stream.write(struct.pack('<4sI', b'YMD2', len(groups)))
        for label, payload in groups.items():
            name = label.encode('utf-8')
            stream.write(struct.pack('<I', len(name)))
            stream.write(name)
            stream.write(struct.pack('<I', len(payload)//28))
            stream.write(payload)
    print('Wrote', DESTINATION, 'with', sum(len(data)//84 for data in groups.values()), 'triangles')


if __name__ == '__main__':
    export()
