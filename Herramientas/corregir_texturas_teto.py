"""
Corrección de texturas de Kasane Teto (uso: python corregir_texturas_teto.py <carpeta_textures>)

Problema: los PNG de la carpeta "textures" de kasane-teto.zip vienen volteados
verticalmente respecto a las imágenes embebidas en el modelo original (.glb).
El FBX (Mixamo -> Blender -> Teto_Clean.fbx) usa las UV del glb, así que con
esos PNG el pelo, el abrigo y los audífonos muestraban manchas negras.

Solución aplicada:
  1. Voltear verticalmente cada PNG (queda idéntico, píxel a píxel, a la
     textura embebida en el .glb).
  2. En Hair_Color, Coat_Color y Headphones (islas UV sobre fondo negro) se
     rellenó el fondo NO usado por las UV con el color de la isla más cercana
     (padding), para que los mipmaps de Unity no oscurezcan los bordes a
     distancia. Ese paso se hizo leyendo las UV de Teto_Clean.fbx; las zonas
     que el modelo sí usa no cambian.
"""
import sys, glob, os
from PIL import Image

carpeta = sys.argv[1] if len(sys.argv) > 1 else "."
for f in sorted(glob.glob(os.path.join(carpeta, "*.png"))):
    Image.open(f).transpose(Image.FLIP_TOP_BOTTOM).save(f)
    print("volteada:", os.path.basename(f))
