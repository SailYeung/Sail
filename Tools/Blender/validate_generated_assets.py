#!/usr/bin/env python3
"""Validate generated Metro Police GLB files and humanoid skinning data."""
import hashlib
import json
import math
import struct
import sys
from pathlib import Path

COMPONENTS = {
    5121: ("B", 1),  # UNSIGNED_BYTE
    5123: ("H", 2),  # UNSIGNED_SHORT
    5125: ("I", 4),  # UNSIGNED_INT
    5126: ("f", 4),  # FLOAT
}
TYPE_WIDTH = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}


def fail(message):
    raise SystemExit("GENERATED ASSET INVALID: " + message)


def load_glb(path):
    raw = path.read_bytes()
    if len(raw) < 20:
        fail("%s is too small to be a GLB" % path)
    magic, version, total_length = struct.unpack_from("<4sII", raw, 0)
    if magic != b"glTF" or version != 2 or total_length != len(raw):
        fail("%s has an invalid GLB header/length" % path)
    offset = 12
    document = None
    binary = b""
    while offset + 8 <= len(raw):
        length, chunk_type = struct.unpack_from("<I4s", raw, offset)
        offset += 8
        chunk = raw[offset:offset + length]
        if len(chunk) != length:
            fail("%s has a truncated GLB chunk" % path)
        if chunk_type == b"JSON":
            document = json.loads(chunk.decode("utf-8").rstrip(" \t\r\n\0"))
        elif chunk_type == b"BIN\0":
            binary = chunk
        offset += length
    if document is None:
        fail("%s has no JSON chunk" % path)
    return document, binary


def accessor_values(document, binary, accessor_index):
    accessors = document.get("accessors", [])
    views = document.get("bufferViews", [])
    if accessor_index < 0 or accessor_index >= len(accessors):
        fail("accessor index is out of range")
    accessor = accessors[accessor_index]
    if "sparse" in accessor:
        fail("sparse accessors are not supported by this validator")
    view_index = accessor.get("bufferView")
    if view_index is None or view_index >= len(views):
        fail("accessor has no valid bufferView")
    view = views[view_index]
    component_type = accessor.get("componentType")
    if component_type not in COMPONENTS:
        fail("unsupported accessor component type %r" % component_type)
    fmt, component_size = COMPONENTS[component_type]
    width = TYPE_WIDTH.get(accessor.get("type"))
    if width is None:
        fail("unsupported accessor type %r" % accessor.get("type"))
    count = accessor.get("count", 0)
    element_size = width * component_size
    stride = view.get("byteStride", element_size)
    start = view.get("byteOffset", 0) + accessor.get("byteOffset", 0)
    if stride < element_size:
        fail("accessor byteStride is smaller than its element")
    values = []
    for index in range(count):
        position = start + index * stride
        if position + element_size > len(binary):
            fail("accessor reads beyond GLB binary chunk")
        row = struct.unpack_from("<" + fmt * width, binary, position)
        if accessor.get("normalized", False) and component_type != 5126:
            maximum = 255 if component_type == 5121 else (65535 if component_type == 5123 else 4294967295)
            row = tuple(value / maximum for value in row)
        values.append(row)
    return values


def material_signature(path):
    document, binary = load_glb(path)
    materials = document.get("materials", [])
    textures = document.get("textures", [])
    images = document.get("images", [])
    views = document.get("bufferViews", [])
    if not materials:
        fail("%s contains no exported materials" % path.name)
    signatures = []
    for material in materials:
        pbr = material.get("pbrMetallicRoughness", {})
        texture_info = pbr.get("baseColorTexture")
        if texture_info is None:
            continue
        texture_index = texture_info.get("index", -1)
        if texture_index < 0 or texture_index >= len(textures):
            fail("%s has an invalid base color texture reference" % path.name)
        image_index = textures[texture_index].get("source", -1)
        if image_index < 0 or image_index >= len(images):
            fail("%s has an invalid material image reference" % path.name)
        image = images[image_index]
        view_index = image.get("bufferView", -1)
        if view_index < 0 or view_index >= len(views):
            fail("%s material texture is not embedded in GLB" % path.name)
        view = views[view_index]
        start = view.get("byteOffset", 0)
        end = start + view.get("byteLength", 0)
        if end > len(binary):
            fail("%s material texture exceeds GLB binary chunk" % path.name)
        signatures.append(hashlib.sha256(binary[start:end]).hexdigest())
    if not signatures:
        fail("%s contains no embedded base color textures" % path.name)
    return tuple(sorted(signatures))


def validate_character(path, label):
    document, binary = load_glb(path)
    skins = document.get("skins", [])
    if not skins:
        fail("%s GLB contains no skin" % label)
    joint_count = max(len(skin.get("joints", [])) for skin in skins)
    if joint_count < 30:
        fail("%s rig has unexpectedly few joints: %d" % (label, joint_count))

    skinned_primitives = 0
    vertex_count = 0
    for mesh in document.get("meshes", []):
        for primitive in mesh.get("primitives", []):
            attributes = primitive.get("attributes", {})
            if "JOINTS_0" not in attributes and "WEIGHTS_0" not in attributes:
                continue
            if "JOINTS_0" not in attributes or "WEIGHTS_0" not in attributes:
                fail("skinned primitive is missing JOINTS_0 or WEIGHTS_0")
            joints0 = accessor_values(document, binary, attributes["JOINTS_0"])
            weights0 = accessor_values(document, binary, attributes["WEIGHTS_0"])
            if len(joints0) != len(weights0):
                fail("joint and weight accessor counts differ")
            joints1 = accessor_values(document, binary, attributes["JOINTS_1"]) if "JOINTS_1" in attributes else None
            weights1 = accessor_values(document, binary, attributes["WEIGHTS_1"]) if "WEIGHTS_1" in attributes else None
            if (joints1 is None) != (weights1 is None):
                fail("secondary joint and weight attributes must appear together")
            if joints1 is not None and len(joints1) != len(joints0):
                fail("secondary joint and weight accessor counts differ")
            for i, (j0, w0) in enumerate(zip(joints0, weights0)):
                joint_values = list(j0)
                weight_values = list(w0)
                if joints1 is not None:
                    joint_values.extend(joints1[i])
                    weight_values.extend(weights1[i])
                if any(int(joint) >= joint_count for joint, weight in zip(joint_values, weight_values) if weight > 1e-6):
                    fail("vertex %d references a joint outside the skin" % i)
                active = [weight for weight in weight_values if weight > 1e-6]
                if len(active) > 2:
                    fail("vertex %d has more than two non-zero skin influences" % i)
                total = sum(weight_values)
                if not math.isfinite(total) or abs(total - 1.0) > 0.025:
                    fail("vertex %d skin weights sum to %.5f" % (i, total))
            skinned_primitives += 1
            vertex_count += len(joints0)
    if skinned_primitives == 0:
        fail("%s GLB contains no skinned mesh primitive" % label)
    print("%s GLB OK: %d joints, %d skinned primitives, %d vertices" %
          (label.upper(), joint_count, skinned_primitives, vertex_count))


def main():
    root = Path(sys.argv[1]) if len(sys.argv) > 1 else Path("Tools/Blender/Generated")
    officer = root / "Officer_Proxy.glb"
    city = root / "MetroCity_Blockout.glb"
    for path in (officer, city):
        if not path.is_file() or path.stat().st_size == 0:
            fail("missing or empty file: %s" % path)
        document, _ = load_glb(path)
        if not document.get("scenes"):
            fail("%s contains no glTF scene" % path)
        print("GLB STRUCTURE OK: %s" % path.name)
    validate_character(officer, "Officer")
    material_signature(officer)
    print("OFFICER PBR TEXTURES OK")
    civilian = root / "Civilian_Proxy.glb"
    if not civilian.is_file() or civilian.stat().st_size == 0:
        fail("missing or empty file: %s" % civilian)
    validate_character(civilian, "Civilian")
    base_palette = material_signature(civilian)
    for variant_name in ("Civilian_Alt_Proxy", "Driver_Proxy", "Suspect_Proxy"):
        variant = root / (variant_name + ".glb")
        if not variant.is_file() or variant.stat().st_size == 0:
            fail("missing or empty file: %s" % variant)
        validate_character(variant, variant_name)
        if material_signature(variant) == base_palette:
            fail("%s does not contain a distinct exported outfit palette" % variant_name)
        print("%s OUTFIT PALETTE OK" % variant_name.upper())
    districts = sorted((root / "Districts").glob("District_*.glb"))
    if len(districts) != 9:
        fail("expected 9 district GLBs, found %d" % len(districts))
    for path in districts:
        document, _ = load_glb(path)
        if not document.get("scenes"):
            fail("%s contains no glTF scene" % path)
    print("DISTRICTS OK: %d GLB sector files" % len(districts))


if __name__ == "__main__":
    main()
