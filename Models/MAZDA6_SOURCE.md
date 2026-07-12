# Mazda 6 source

The runtime file `mazda_6.obj` is generated from the user's legally acquired
`mazda 6 corona.obj` asset. The purchased source and generated runtime mesh are
not distributed with this repository.

Run the converter from the project root:

```powershell
python Tools\import_mazda6_obj.py "C:\path\to\mazda 6 corona.obj"
```

The importer preserves geometry and normals, identifies body, glass, lights,
trim, wheels, tires, brakes, and interior components, and assigns the colors
used by the OpenGL renderer.
