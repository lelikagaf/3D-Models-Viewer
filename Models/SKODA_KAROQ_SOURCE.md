# Skoda Karoq 2018 source

The runtime file `skoda_karoq_2018.obj` is generated from the user's legally
acquired `OBJ low poly.obj` asset. The purchased source and generated runtime
mesh are not distributed with this repository.

Run the converter from the project root:

```powershell
python Tools\import_karoq_obj.py "C:\path\to\OBJ low poly.obj"
```

The importer preserves geometry and exported normals, identifies body panels,
glass, lights, wheels, tires, trim, and the rear plate, and assigns the colors
used by the OpenGL renderer.
