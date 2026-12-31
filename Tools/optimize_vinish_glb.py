#!/usr/bin/env python3
"""
Pure-Python glTF 2.0 GLB optimizer for Android mobile (Unity 6.7 / glTFast).
Extracts a chosen LOD scene (default scene 2 = LOD2), strips Nitro_Flame nodes,
removes KHR_materials_clearcoat, strips _LOD2 node name suffixes, ensures a single
valid root node (zero root/child overlap), and garbage-collects all unused meshes,
accessors, bufferViews, materials, textures, images, samplers, and animations.
Preserves asset.copyright attribution verbatim (CC BY 4.0).
"""
import json
import os
import struct
import sys


def load_glb(path):
    with open(path, "rb") as f:
        magic, ver, length = struct.unpack("<III", f.read(12))
        assert magic == 0x46546C67 and ver == 2, f"Invalid GLB: {path}"
        jlen, jtype = struct.unpack("<II", f.read(8))
        assert jtype == 0x4E4F534A
        gltf = json.loads(f.read(jlen).decode("utf-8"))
        blen, btype = struct.unpack("<II", f.read(8))
        assert btype == 0x004E4942
        blob = f.read(blen)
    return gltf, blob


def optimize_glb(src_path, dst_path, scene_idx=2, drop_prefixes=("Nitro_Flame",)):
    g, blob = load_glb(src_path)
    src_scene = g["scenes"][scene_idx]

    # Collect reachable nodes (filtering drop_prefixes)
    keep_nodes = []
    node_set = set()
    node_children_map = {}

    def walk(ni):
        if ni in node_set:
            return False
        n = g["nodes"][ni]
        name = n.get("name", "")
        if any(name.startswith(pf) for pf in drop_prefixes):
            return False
        node_set.add(ni)
        keep_nodes.append(ni)
        kept_ch = []
        for c in n.get("children", []):
            if walk(c):
                kept_ch.append(c)
        node_children_map[ni] = kept_ch
        return True

    raw_roots = [r for r in src_scene.get("nodes", []) if walk(r)]
    # Remove any root that is also a child of another kept node
    all_children = {c for ch in node_children_map.values() for c in ch}
    clean_roots = [r for r in raw_roots if r not in all_children]

    node_remap = {old: new for new, old in enumerate(keep_nodes)}

    # Collect meshes, materials, textures, images, samplers, accessors, bufferViews
    used_meshes = set()
    for ni in keep_nodes:
        if "mesh" in g["nodes"][ni]:
            used_meshes.add(g["nodes"][ni]["mesh"])
    used_meshes = sorted(used_meshes)
    mesh_remap = {old: new for new, old in enumerate(used_meshes)}

    used_mats = set()
    used_accs = set()
    for mi in used_meshes:
        for p in g["meshes"][mi]["primitives"]:
            if "material" in p:
                used_mats.add(p["material"])
            if "indices" in p:
                used_accs.add(p["indices"])
            for av in p.get("attributes", {}).values():
                used_accs.add(av)
    used_mats = sorted(used_mats)
    mat_remap = {old: new for new, old in enumerate(used_mats)}

    used_texs = set()
    for mi in used_mats:
        m = g["materials"][mi]
        # Scan any *Texture reference dicts cleanly
        def scan_tex(obj):
            if isinstance(obj, dict):
                for k, v in obj.items():
                    if k.endswith("Texture") and isinstance(v, dict) and "index" in v:
                        used_texs.add(v["index"])
                    elif k != "extensions":
                        scan_tex(v)
            elif isinstance(obj, list):
                for item in obj:
                    scan_tex(item)
        scan_tex(m)
    used_texs = sorted(used_texs)
    tex_remap = {old: new for new, old in enumerate(used_texs)}

    used_imgs = set()
    used_samps = set()
    for ti in used_texs:
        t = g["textures"][ti]
        if "source" in t:
            used_imgs.add(t["source"])
        if "sampler" in t:
            used_samps.add(t["sampler"])
    used_imgs = sorted(used_imgs)
    img_remap = {old: new for new, old in enumerate(used_imgs)}
    used_samps = sorted(used_samps)
    samp_remap = {old: new for new, old in enumerate(used_samps)}

    used_bvs = set()
    for ai in used_accs:
        if "bufferView" in g["accessors"][ai]:
            used_bvs.add(g["accessors"][ai]["bufferView"])
    for ii in used_imgs:
        if "bufferView" in g["images"][ii]:
            used_bvs.add(g["images"][ii]["bufferView"])
    used_bvs = sorted(used_bvs)
    bv_remap = {old: new for new, old in enumerate(used_bvs)}

    # Rebuild compact 4-byte-aligned binary buffer
    new_blob = bytearray()
    new_bvs = []
    for old_bvi in used_bvs:
        bv = dict(g["bufferViews"][old_bvi])
        off = bv.get("byteOffset", 0)
        length = bv["byteLength"]
        pad = (-len(new_blob)) % 4
        if pad:
            new_blob.extend(b"\x00" * pad)
        new_off = len(new_blob)
        new_blob.extend(blob[off:off + length])
        bv["buffer"] = 0
        bv["byteOffset"] = new_off
        new_bvs.append(bv)
    bpad = (-len(new_blob)) % 4
    if bpad:
        new_blob.extend(b"\x00" * bpad)

    new_accs = []
    acc_remap = {old: new for new, old in enumerate(sorted(used_accs))}
    for old_ai in sorted(used_accs):
        a = dict(g["accessors"][old_ai])
        if "bufferView" in a:
            a["bufferView"] = bv_remap[a["bufferView"]]
        new_accs.append(a)

    new_imgs = []
    for old_ii in used_imgs:
        im = dict(g["images"][old_ii])
        if "bufferView" in im:
            im["bufferView"] = bv_remap[im["bufferView"]]
        new_imgs.append(im)

    new_samps = [dict(g["samplers"][i]) for i in used_samps]
    new_texs = []
    for old_ti in used_texs:
        t = dict(g["textures"][old_ti])
        if "source" in t:
            t["source"] = img_remap[t["source"]]
        if "sampler" in t:
            t["sampler"] = samp_remap[t["sampler"]]
        new_texs.append(t)

    def remap_tex_refs(obj):
        if isinstance(obj, dict):
            out = {}
            for k, v in obj.items():
                if k == "extensions":
                    continue  # Strip KHR_materials_clearcoat and other non-core extensions
                if k.endswith("Texture") and isinstance(v, dict) and "index" in v:
                    nv = dict(v)
                    nv["index"] = tex_remap[v["index"]]
                    out[k] = nv
                else:
                    out[k] = remap_tex_refs(v)
            return out
        if isinstance(obj, list):
            return [remap_tex_refs(x) for x in obj]
        return obj

    new_mats = [remap_tex_refs(g["materials"][old_mi]) for old_mi in used_mats]

    new_meshes = []
    for old_mi in used_meshes:
        m = dict(g["meshes"][old_mi])
        new_prims = []
        for p in m["primitives"]:
            np = dict(p)
            if "material" in np:
                np["material"] = mat_remap[np["material"]]
            if "indices" in np:
                np["indices"] = acc_remap[np["indices"]]
            if "attributes" in np:
                np["attributes"] = {k: acc_remap[v] for k, v in np["attributes"].items()}
            new_prims.append(np)
        m["primitives"] = new_prims
        new_meshes.append(m)

    new_nodes = []
    for old_ni in keep_nodes:
        n = dict(g["nodes"][old_ni])
        name = n.get("name", "")
        if name.endswith("_LOD2"):
            name = name[:-5]
        elif name.endswith("_LOD1"):
            name = name[:-5]
        n["name"] = name
        n.pop("extensions", None)
        n.pop("skin", None)
        if "mesh" in n:
            n["mesh"] = mesh_remap[n["mesh"]]
        ch = [node_remap[c] for c in node_children_map[old_ni]]
        if ch:
            n["children"] = ch
        else:
            n.pop("children", None)
        new_nodes.append(n)

    roots_remapped = [node_remap[r] for r in clean_roots]
    if len(roots_remapped) > 1:
        wrap_idx = len(new_nodes)
        new_nodes.append({"name": "ModelRoot", "children": roots_remapped})
        roots_remapped = [wrap_idx]

    out_gltf = {
        "asset": g.get("asset", {"version": "2.0"}),
        "scene": 0,
        "scenes": [{"name": "Scene", "nodes": roots_remapped}],
        "nodes": new_nodes,
        "meshes": new_meshes,
        "materials": new_mats,
        "accessors": new_accs,
        "bufferViews": new_bvs,
        "buffers": [{"byteLength": len(new_blob)}],
    }
    if new_texs:
        out_gltf["textures"] = new_texs
    if new_imgs:
        out_gltf["images"] = new_imgs
    if new_samps:
        out_gltf["samplers"] = new_samps

    jbytes = json.dumps(out_gltf, separators=(",", ":")).encode("utf-8")
    jpad = (-len(jbytes)) % 4
    if jpad:
        jbytes += b" " * jpad

    total = 12 + 8 + len(jbytes) + 8 + len(new_blob)
    os.makedirs(os.path.dirname(dst_path), exist_ok=True)
    with open(dst_path, "wb") as f:
        f.write(struct.pack("<III", 0x46546C67, 2, total))
        f.write(struct.pack("<II", len(jbytes), 0x4E4F534A))
        f.write(jbytes)
        f.write(struct.pack("<II", len(new_blob), 0x004E4942))
        f.write(new_blob)

    src_mb = os.path.getsize(src_path) / (1024 * 1024)
    dst_mb = os.path.getsize(dst_path) / (1024 * 1024)
    tris = 0
    for nm in new_meshes:
        for p in nm["primitives"]:
            if "indices" in p:
                tris += new_accs[p["indices"]]["count"] // 3
            else:
                tris += new_accs[p["attributes"]["POSITION"]]["count"] // 3
    print(f"OK {os.path.basename(dst_path):30s} {src_mb:5.2f} -> {dst_mb:5.2f} MB  tris={tris:6d}  mats={len(new_mats):2d}  imgs={len(new_imgs):2d}  nodes={len(new_nodes):2d}")


if __name__ == "__main__":
    raw_dir = sys.argv[1]
    targets = [
        (f"{raw_dir}/champagne-grand-coupe.glb", "Assets/_Project/Models/Vehicles/coupe_champagne.glb", 2),
        (f"{raw_dir}/slate-shark-supercar.glb", "Assets/_Project/Models/Vehicles/supercar_slate.glb", 2),
        (f"{raw_dir}/pearl-electric-supercar.glb", "Assets/_Project/Models/Vehicles/supercar_pearl.glb", 2),
        (f"{raw_dir}/bronze-grand-cabriolet.glb", "Assets/_Project/Models/Vehicles/cabriolet_bronze.glb", 2),
        (f"{raw_dir}/steel-blue-fastback.glb", "Assets/_Project/Models/Vehicles/fastback_blue.glb", 2),
        (f"{raw_dir}/luxury-mall-building.glb", "Assets/_Project/Models/Buildings/luxury_mall_building.glb", 2),
        (f"{raw_dir}/mall-front-entrance.glb", "Assets/_Project/Models/Buildings/mall_front_entrance.glb", 2),
    ]
    for s, d, si in targets:
        optimize_glb(s, d, scene_idx=si)
