"""
Builds the city models in Blender and exports them to Assets/Resources/Art/CityModels.

In Blender's Python console (or through the Blender MCP):
    exec(open(r"<project>/Tools~/Blender/build_city.py").read())
    export_all()                 # every FBX
    preview_property(39)         # one property's six levels side by side, nothing exported
"""
import importlib, os, sys

_here = os.path.dirname(os.path.abspath(__file__)) if "__file__" in dir() else None
if _here is None:
    _here = os.path.join(os.path.dirname(bpy.data.filepath), "Tools~", "Blender")  # noqa: F821
if _here not in sys.path:
    sys.path.insert(0, _here)

import city_core, city_parts, city_properties  # noqa: E402

for _m in (city_core, city_parts, city_properties):
    importlib.reload(_m)
for _name in ("city_towers", "city_specials", "city_vehicles"):
    if _name in sys.modules:
        importlib.reload(sys.modules[_name])


def preview(groups, spacing=1.0):
    city_core.clear_scene()
    return city_core.assemble(groups, spacing=spacing)


def preview_property(index, spacing=0.9):
    return preview(city_properties.build(index), spacing)


def export_properties(indices=None):
    for index in indices or city_properties.PROPERTIES:
        city_core.export("Property%02d" % index, city_properties.build(index))


def export_towers():
    import city_towers
    city_core.export("Towers", city_towers.build())


def export_specials():
    import city_specials
    city_core.export("Specials", city_specials.build())


def export_all():
    export_properties()
    export_towers()
    export_specials()
    export_vehicles()
    export_colosseum()
    export_landmarks()
    for module, fbx in (("city_streetprops", "StreetProps"), ("city_jail", "Jail"), ("city_world", "World"),
                        ("city_lotfx", "LotFx"), ("city_people", "People"), ("city_trees", "Trees"),
                        ("city_parks", "Parks")):
        city_core.export(fbx, importlib.reload(importlib.import_module(module)).build())
    city_core.clear_scene()


def export_vehicles():
    import city_vehicles
    importlib.reload(city_vehicles)
    city_core.export("Vehicles", city_vehicles.build())


def export_colosseum():
    import city_colosseum
    importlib.reload(city_colosseum)
    city_core.export("Colosseum", city_colosseum.build())


def export_landmarks():
    import city_landmarks
    importlib.reload(city_landmarks)
    city_core.export("Landmarks", city_landmarks.build())
