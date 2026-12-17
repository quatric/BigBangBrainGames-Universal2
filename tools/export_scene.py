#!/usr/bin/env python3
"""Export the 3D scene of a Big Bang Brain Games app (level0 + sharedassets) for the Unity port.

usage: export_scene.py <app Contents/Data dir> <out dir>
Writes scene.json (hierarchy, camera, lights, renderers), meshes/<id>.json and textures/<id>.png.
Only what level0 instantiates is exported: prefabs that scripts spawn later are skipped.
"""

import io, json, os, re, struct, sys

sys.path.insert(0, os.path.dirname(__file__))
from unity1 import Serialized
from PIL import Image
import extract_textures as et


def main(data, out):
    lv = Serialized(os.path.join(data, "level0"))
    sh = Serialized(os.path.join(data, "sharedassets.assets"))
    files = {0: (lv, {o["id"]: o for o in lv.objects}), 1: (sh, {o["id"]: o for o in sh.objects})}
    cache = {}

    def get(fid, pid):
        if fid not in files or pid not in files[fid][1]:
            return None, None
        key = (fid, pid)
        if key not in cache:
            ser, by = files[fid]
            o = by[pid]
            try:
                cache[key] = (o, ser.read(o)[0])
            except Exception:
                cache[key] = (o, None)
        return cache[key]

    def ptr(p, ctx=0):
        return ((ctx if p["m_FileID"] == 0 else p["m_FileID"]), p["m_PathID"]) if p and p["m_PathID"] else None

    os.makedirs(os.path.join(out, "meshes"), exist_ok=True)
    os.makedirs(os.path.join(out, "textures"), exist_ok=True)
    textures, meshes, materials = {}, {}, {}

    def export_texture(fid, pid):
        key = "%d_%d" % (fid, pid)
        if key in textures:
            return key
        o, v = get(fid, pid)
        if not v:
            return None
        if "m_TextureFormat" not in v:
            return None
        w, h, fmt = v["m_Width"], v["m_Height"], v["m_TextureFormat"]
        raw = v["image data"]
        im = et.decode(raw, dict(w=w, h=h, fmt=fmt, data=0))
        if im is None:
            return None
        im.save(os.path.join(out, "textures", key + ".png"))
        textures[key] = dict(name=v["m_Name"], alpha=fmt in (1, 2, 4, 5, 11, 12), w=w, h=h)
        return key

    def export_mesh(fid, pid):
        key = "%d_%d" % (fid, pid)
        if key in meshes:
            return key
        o, v = get(fid, pid)
        if not v:
            return None
        verts = [c for p in v["m_Vertices"]["Array"] for c in (p["x"], p["y"], p["z"])]
        uv = [c for p in v["m_UV"]["Array"] for c in (p["x"], p["y"])]
        uv1 = [c for p in v["m_UV1"]["Array"] for c in (p["x"], p["y"])]
        nrm = [c for t in v["m_TangentSpace"]["Array"] for c in (t["normal"]["x"], t["normal"]["y"], t["normal"]["z"])]
        subs = []
        lods = v["m_LODData"]["Array"]
        for md in lods[0]["m_MeshData"]["Array"] if lods else []:
            tris = []
            for f in md["faces"]["Array"]:
                tris += [f["v1"], f["v2"], f["v3"]]
            strip = md["strips"]["Array"]  # one flat triangle strip (degenerate triangles join its parts)
            for i in range(len(strip) - 2):
                a, b, c = strip[i], strip[i + 1], strip[i + 2]
                if a == b or b == c or a == c:
                    continue
                tris += [a, b, c] if i % 2 == 0 else [a, c, b]
            subs.append(tris)
        json.dump(
            dict(name=v["m_Name"], vertices=verts, uv=uv, uv1=uv1, normals=nrm, subs=[dict(tris=t) for t in subs]),
            open(os.path.join(out, "meshes", key + ".json"), "w"),
            separators=(",", ":"),
        )
        meshes[key] = v["m_Name"]
        return key

    def export_material(fid, pid):
        key = "%d_%d" % (fid, pid)
        if key in materials:
            return key
        o, v = get(fid, pid)
        if not v:
            return None
        props = v["m_SavedProperties"]
        col = {c["first"]["name"]: [c["second"][k] for k in "rgba"] for c in props["m_Colors"]["Array"]}
        texs = {}
        main = None
        scale = [1, 1]
        offset = [0, 0]
        for t in props["m_TexEnvs"]["Array"]:
            nm = t["first"]["name"]
            p = ptr(t["second"]["m_Texture"], fid)
            k = export_texture(*p) if p else None
            if k:
                texs[nm] = k
            if nm == "_MainTex" or (main is None and k):
                main = k if k else main
                scale = [t["second"]["m_Scale"]["x"], t["second"]["m_Scale"]["y"]]
                offset = [t["second"]["m_Offset"]["x"], t["second"]["m_Offset"]["y"]]
        shp = ptr(v["m_Shader"], fid)
        so, sv = get(*shp) if shp else (None, None)
        shname = sv["m_Name"] if sv and "m_Name" in sv else ""
        materials[key] = dict(
            shaderName=shname,
            name=v["m_Name"],
            color=col.get("_Color", [1, 1, 1, 1]),
            texture=main,
            textures=texs,
            scale=scale,
            offset=offset,
            shader=list(shp) if shp else [0, 0],
            alpha=bool(main and textures[main]["alpha"]),
        )
        return key

    # transforms by game object
    tf = {}
    lv_by = files[0][1]

    def pr_data(cv):
        return dict(
            stretch=bool(cv["m_StretchParticles"]),
            maxSize=cv["m_MaxParticleSize"],
            tx=cv["UV Animation"]["x Tile"],
            ty=cv["UV Animation"]["y Tile"],
            cycles=cv["UV Animation"]["cycles"],
        )

    def em_data(cv):
        return dict(
            emit=bool(cv["m_Emit"]),
            minSize=cv["minSize"],
            maxSize=cv["maxSize"],
            minEnergy=cv["minEnergy"],
            maxEnergy=cv["maxEnergy"],
            minEmission=cv["minEmission"],
            maxEmission=cv["maxEmission"],
            world=[cv["worldVelocity"][k] for k in "xyz"],
            local=[cv["localVelocity"][k] for k in "xyz"],
            rnd=[cv["rndVelocity"][k] for k in "xyz"],
            tangent=[cv["tangentVelocity"][k] for k in "xyz"],
            simWorld=bool(cv["Simulate in Worldspace?"]),
            oneShot=bool(cv["m_OneShot"]),
            ellipsoid=[cv["m_Ellipsoid"][k] for k in "xyz"],
            minRange=cv["m_MinEmitterRange"],
        )

    def pa_data(cv):
        return dict(
            animColor=bool(cv["Does Animate Color?"]),
            colors=[cv["colorAnimation[%d]" % i]["rgba"] for i in range(5)],
            sizeGrow=cv["sizeGrow"],
            rnd=[cv["rndForce"][k] for k in "xyz"],
            force=[cv["force"][k] for k in "xyz"],
            damping=cv["damping"],
            autodestruct=bool(cv["autodestruct"]),
            rotAxis=[cv["localRotationAxis"][k] for k in "xyz"],
        )

    for o in lv.objects:
        if o["cls"] == 4:
            v = lv.read(o)[0]
            tf[v["m_GameObject"]["m_PathID"]] = (o["id"], v)
    tf_owner = {t[0]: g for g, t in tf.items()}
    nodes = []
    for o in lv.objects:
        if o["cls"] != 1:
            continue
        g = lv.read(o)[0]
        tid, t = tf[o["id"]]
        node = dict(
            id=o["id"],
            name=g["m_Name"],
            active=bool(g["m_IsActive"]),
            layer=g["m_Layer"],
            parent=tf_owner.get(t["m_Father"]["m_PathID"], 0),
            pos=[t["m_LocalPosition"][k] for k in "xyz"],
            rot=[t["m_LocalRotation"][k] for k in "xyzw"],
            scale=[t["m_LocalScale"][k] for k in "xyz"],
        )
        for c in g["m_Component"]["Array"]:
            co, cv = get(0, c["second"]["m_PathID"])
            if cv is None:
                continue
            if co["cls"] == 33:
                p = ptr(cv["m_Mesh"])
                if p:
                    node["mesh"] = export_mesh(*p)
            elif co["cls"] == 23:
                node["enabled"] = bool(cv["m_Enabled"])
                node["materials"] = [export_material(*ptr(m)) if ptr(m) else None for m in cv["m_Materials"]["Array"]]
            elif co["cls"] == 20:
                node["camera"] = dict(
                    fov=cv["field of view"],
                    near=cv["near clip plane"],
                    far=cv["far clip plane"],
                    ortho=bool(cv["is ortho graphic"]),
                    orthoSize=cv["orthographic size"],
                    clear=cv["m_ClearFlags"],
                    color=[cv["m_BackGroundColor"][k] for k in "rgba"],
                )
            elif co["cls"] == 26:  # particle renderer
                node["materials"] = [export_material(*ptr(m)) if ptr(m) else None for m in cv["m_Materials"]["Array"]]
                node["pr"] = pr_data(cv)
            elif co["cls"] == 15:  # ellipsoid emitter
                node["em"] = em_data(cv)
            elif co["cls"] == 12:  # particle animator
                node["pa"] = pa_data(cv)
            elif co["cls"] == 114:  # the few scenery scripts that move things
                sp = ptr(cv["m_Script"], 0)
                so, sv = get(*sp) if sp else (None, None)
                cn = sv.get("m_ClassName") if sv else None
                if cn == "ConstantRotation":
                    node["spin"] = [cv["rotVector"][k] * cv["magnitude"] for k in "xyz"]
                elif cn == "RandomRotationAtStart":
                    node["randRot"] = [cv["axisToRandomize"], cv["randomizationAmount"]]
                elif cn == "Jitter":
                    node["jitter"] = [cv["speed"]] + [cv["range"][k] for k in "xyz"]
            elif co["cls"] in (65, 135, 64):  # box, sphere, mesh colliders (the cookie flings what it hits)
                node["colKind"] = {65: 1, 135: 2, 64: 3}[co["cls"]]
                node["colTrig"] = bool(cv["m_IsTrigger"])
                if co["cls"] != 64:
                    node["colC"] = [cv["m_Center"][k] for k in "xyz"]
                if co["cls"] == 65:
                    node["colS"] = [cv["m_Size"][k] for k in "xyz"]
                if co["cls"] == 135:
                    node["colS"] = [cv["m_Radius"], 0, 0]
            elif co["cls"] == 108:
                node["light"] = dict(
                    type=cv["m_Type"],
                    color=[cv["m_Color"][k] for k in "rgba"],
                    range=cv["m_Range"],
                    spot=cv["m_SpotAngle"],
                    enabled=bool(cv["m_Enabled"]),
                )
        node.setdefault("colKind", 0)
        node.setdefault("colTrig", False)
        node.setdefault("colC", [0, 0, 0])
        node.setdefault("colS", [1, 1, 1])
        node.setdefault("mesh", "")
        node.setdefault("materials", [])
        node["materials"] = [m or "" for m in node["materials"]]
        node.setdefault("enabled", True)
        node["hasEm"] = "em" in node
        node["hasPa"] = "pa" in node
        node["hasPr"] = "pr" in node
        node.setdefault(
            "em",
            dict(
                emit=False,
                minSize=1,
                maxSize=1,
                minEnergy=1,
                maxEnergy=1,
                minEmission=0,
                maxEmission=0,
                world=[0] * 3,
                local=[0] * 3,
                rnd=[0] * 3,
                tangent=[0] * 3,
                simWorld=False,
                oneShot=False,
                ellipsoid=[0] * 3,
                minRange=0,
            ),
        )
        node.setdefault(
            "pa",
            dict(
                animColor=False,
                colors=[4294967295] * 5,
                sizeGrow=0,
                rnd=[0] * 3,
                force=[0] * 3,
                damping=1,
                autodestruct=False,
                rotAxis=[0] * 3,
            ),
        )
        node.setdefault("pr", dict(stretch=False, maxSize=0.25, tx=1, ty=1, cycles=1))
        node["spin"] = node.get("spin", [0, 0, 0])
        node["randRot"] = node.get("randRot", [0, 0])
        node["jitter"] = node.get("jitter", [0, 0, 0, 0])
        node["hasCamera"] = "camera" in node
        node["hasLight"] = "light" in node
        node.setdefault(
            "camera", dict(fov=60, near=0.3, far=1000, ortho=False, orthoSize=5, clear=1, color=[0, 0, 0, 1])
        )
        node.setdefault("light", dict(type=2, color=[1, 1, 1, 1], range=10, spot=30, enabled=True))
        nodes.append(node)
    # easter-egg characters: the Petri peek-in (a GUITexture animated by clips) and the shark fin (Echo, Fallacy)
    extras = dict(
        hasPetri=False,
        hasShark=False,
        eggs=[],
        petri=dict(texture="", sx=0, sy=0, color=[1, 1, 1, 1], delayMin=100, delayMax=1000, clips=[]),
        shark=dict(delayMin=100, delayMax=1000, freqMin=200, freqMax=500, nodes=[]),
    )

    def walk_prefab(root_tpid):
        out = []

        def walk(pid, parent):
            _, t = get(1, pid)
            g = sh.read(files[1][1][t["m_GameObject"]["m_PathID"]])[0]
            nd = dict(
                id=pid + 5000000,
                name=g["m_Name"],
                parent=parent,
                pos=[t["m_LocalPosition"][k] for k in "xyz"],
                rot=[t["m_LocalRotation"][k] for k in "xyzw"],
                scale=[t["m_LocalScale"][k] for k in "xyz"],
                mesh="",
                materials=[],
                spin=[0, 0, 0],
                initVel=[0, 0, 0],
                force=[0, 0, 0],
                hasBody=False,
                gravity=False,
                drag=0,
                mass=1,
                hasClick=False,
                hasSphere=False,
                sphereC=[0, 0, 0],
                sphereR=0,
                hitSound="",
                hitVol=1,
                clickAmount=0,
                clickLength=1,
                clickSound="",
                clickVol=1,
                clickThreshold=0,
                clickDelay=0,
                wheeSound="",
            )
            for c in g["m_Component"]["Array"]:
                co, cv = get(1, c["second"]["m_PathID"])
                if cv is None:
                    continue
                if co["cls"] == 33 and ptr(cv["m_Mesh"], 1):
                    nd["mesh"] = export_mesh(*ptr(cv["m_Mesh"], 1))
                elif co["cls"] == 23:
                    nd["materials"] = [export_material(*ptr(m, 1)) or "" for m in cv["m_Materials"]["Array"]]
                elif co["cls"] == 54:
                    nd.update(hasBody=True, gravity=bool(cv["m_UseGravity"]), drag=cv["m_Drag"], mass=cv["m_Mass"])
                elif co["cls"] == 135:
                    nd.update(hasSphere=True, sphereC=[cv["m_Center"][k] for k in "xyz"], sphereR=cv["m_Radius"])
                elif co["cls"] == 82:
                    nd["wheeSound"] = export_audio(cv["m_audioClip"])
                elif co["cls"] == 75:
                    nd["force"] = [cv["m_Force"][k] for k in "xyz"]
                elif co["cls"] == 114:
                    if "rotVector" in cv:
                        nd["spin"] = [cv["rotVector"][k] * cv["magnitude"] for k in "xyz"]
                    if "flightInLength" in cv:
                        hs = crumb(cv["soundEffect"])
                        nd.update(hitSound=hs[0], hitVol=hs[1])
                    if "increaseAmount" in cv:
                        cs = crumb(cv["sound"])
                        nd.update(
                            hasClick=True,
                            clickAmount=cv["increaseAmount"],
                            clickLength=cv["increaseLength"],
                            clickSound=cs[0],
                            clickVol=cs[1],
                            clickThreshold=cv["wheeThreshold"],
                            clickDelay=cv["delayUntilEnabled"],
                        )
                    if "initialVelocity" in cv:
                        nd["initVel"] = [cv["initialVelocity"][k] for k in "xyz"]
            out.append(nd)
            for ch in t["m_Children"]["Array"]:
                walk(ch["m_PathID"], nd["id"])

        walk(root_tpid, 0)
        return out

    audio = {}

    def export_audio(p_):
        """Write the Ogg stream of an AudioClip the scripts reference; returns its file stem."""
        q = ptr(p_, 1) if p_ else None
        if not q:
            return ""
        o, v = get(*q)
        if not v or "audio data" not in v:
            return ""
        raw = bytes(v["audio data"])
        ogg = raw.startswith(b"OggS")
        if not ogg and v.get("m_Format") != 2:
            return ""
        stem = re.sub(r"[^A-Za-z0-9_-]+", "_", v["m_Name"]).strip("_") or "clip%d" % q[1]
        if stem not in audio:
            os.makedirs(os.path.join(out, "audio"), exist_ok=True)
            if ogg:
                open(os.path.join(out, "audio", stem + ".ogg"), "wb").write(raw)
            else:  # raw 16-bit mono PCM (the whistles, the burst): keep whichever byte order is smoother, and wrap it as a WAV
                n = len(raw) // 2

                def rough(fmt):
                    return sum(
                        abs(a - b)
                        for a, b in zip(
                            struct.unpack(fmt % n, raw[: n * 2])[:2000], struct.unpack(fmt % n, raw[: n * 2])[1:2001]
                        )
                    )

                big = rough(">%dh") < rough("<%dh")
                pcm = struct.pack("<%dh" % n, *struct.unpack((">%dh" if big else "<%dh") % n, raw[: n * 2]))
                fr = v["m_Frequency"]
                open(os.path.join(out, "audio", stem + ".wav"), "wb").write(
                    b"RIFF"
                    + struct.pack("<I", 36 + len(pcm))
                    + b"WAVEfmt "
                    + struct.pack("<IHHIIHH", 16, 1, 1, fr, fr * 2, 2, 16)
                    + b"data"
                    + struct.pack("<I", len(pcm))
                    + pcm
                )
            audio[stem] = 1
        return stem

    def crumb(c):
        return (export_audio(c["clip"]), c["volume"]) if c and "clip" in c else ("", 1.0)

    def source_clip(gid):
        for c in lv.read(lv_by[gid])[0]["m_Component"]["Array"]:
            co, cv = get(0, c["second"]["m_PathID"])
            if co and co["cls"] == 82:
                return export_audio(cv["m_audioClip"]), cv["m_Volume"]
        return "", 1.0

    clipcache = {}

    def read_clip(fid, pid):
        o, v = get(fid, pid)
        if not v or "m_PositionCurves" not in v:
            return None
        keys = v["m_PositionCurves"]["Array"][0]["curve"]["m_Curve"]["Array"] if v["m_PositionCurves"]["Array"] else []
        return dict(
            name=v["m_Name"],
            times=[k["time"] for k in keys],
            xs=[k["value"]["x"] for k in keys],
            ys=[k["value"]["y"] for k in keys],
        )

    for o in lv.objects:
        if o["cls"] != 114:
            continue
        v = lv.read(o)[0]
        sp = ptr(v["m_Script"], 0)
        so, sv = get(*sp) if sp else (None, None)
        cn = sv.get("m_ClassName") if sv else None
        if cn == "Petri":
            gid = v["m_GameObject"]["m_PathID"]
            gt = tf[gid][1]
            tex = None
            for c in lv.read(lv_by[gid])[0]["m_Component"]["Array"]:
                co, cv = get(0, c["second"]["m_PathID"])
                if co and co["cls"] == 131 and cv["m_Texture"]["m_PathID"]:
                    tex = export_texture(*ptr(cv["m_Texture"], 0))
                    col = [cv["m_Color"][k] for k in "rgba"]
            if not tex:
                continue
            clips = [read_clip(*ptr(a, 0)) for a in v["animations"]["Array"]]
            extras["hasPetri"] = True
            extras["petri"] = dict(
                texture=tex,
                sx=gt["m_LocalScale"]["x"],
                sy=gt["m_LocalScale"]["y"],
                px=gt["m_LocalPosition"]["x"],
                py=gt["m_LocalPosition"]["y"],
                color=col,
                delayMin=v["initialDelay"]["min"],
                delayMax=v["initialDelay"]["max"],
                clips=[c for c in clips if c],
                sounds=[x for x in (export_audio(a) for a in v["sounds"]["Array"]) if x],
                soundDelays=list(v["delaysToPlaySounds"]["Array"]),
                soundVol=source_clip(gid)[1],
                customs=list(v["customAnimations"]["Array"]),
            )
        elif cn == "Shark":
            fin = ptr(v["sharkFinPrefab"], 0)
            if not fin:
                continue
            fo, ft = get(*fin)
            extras["hasShark"] = True
            extras["shark"] = dict(
                delayMin=v["initialDelay"]["min"],
                delayMax=v["initialDelay"]["max"],
                freqMin=v["frequency"]["min"],
                freqMax=v["frequency"]["max"],
                nodes=walk_prefab(fin[1]),
                crumb=crumb(v.get("crumb"))[0],
                crumbVol=crumb(v.get("crumb"))[1],
                yay=crumb(v.get("yayCrumb"))[0],
                yayVol=crumb(v.get("yayCrumb"))[1],
                startX=ft["m_LocalPosition"]["x"],
                startY=ft["m_LocalPosition"]["y"],
                startZ=ft["m_LocalPosition"]["z"],
            )
        elif cn in ("Cookie", "Flower", "SoundAndInstantiateResponder"):
            gid = v["m_GameObject"]["m_PathID"]
            pf = ptr(v.get("cookiePrefab") or v.get("flowerPrefab") or v["prefab"], 0)
            if not pf:
                continue
            po, pv = get(*pf)
            troot = pf[1]
            if po["cls"] == 1:
                troot = next(
                    files[1][1][c["second"]["m_PathID"]]["id"]
                    for c in pv["m_Component"]["Array"]
                    if files[1][1][c["second"]["m_PathID"]]["cls"] == 4
                )
            hb = None
            for o2 in lv.objects:
                if o2["cls"] != 114:
                    continue
                v2 = lv.read(o2)[0]
                if "circularButtonOrigin" in v2 and v2["messagee"]["m_PathID"] == gid:
                    hb = v2
            if not hb:
                continue

            def node_of(p_):
                q = ptr(p_, 0) if p_ else None
                return tf_owner.get(q[1], 0) if q else 0

            _, rt = get(1, troot)
            egg = dict(
                kind={"Cookie": "cookie", "Flower": "flower"}.get(cn, "donut"),
                ox=hb["circularButtonOrigin"]["x"],
                oy=hb["circularButtonOrigin"]["y"],
                radius=hb["circularButtonRadius"],
                hoverDelay=hb["hoverDelayUntilActivate"],
                nodes=walk_prefab(troot),
                spawn=node_of(v.get("cookieSpawn") or v.get("flowerSpawn")),
                goal=node_of(v.get("cookieGoal")),
                parent=node_of(v.get("parentToBe")),
                flyTime=v.get("flyTime", 0),
                delayUntilEffect=v.get("delayUntilEffectWorks", 0),
                turnOff=v.get("delayUntilTurnOffWorks", 0),
                cgoal=node_of(v.get("collidedGoal")),
                outLen=v.get("collidedFlightOutLength", 1),
                inLen=v.get("collidedFlightInLength", 6),
            )
            if cn == "Cookie":
                a, b = crumb(v.get("activateCrumb")), crumb(v.get("deactivateCrumb"))
            elif cn == "Flower":
                a, b = crumb(v.get("growCrumb")), crumb(v.get("shrinkCrumb"))
            else:
                a, b = source_clip(gid), ("", 1.0)
            egg.update(
                actions=list(v["characterActions"]["Array"]) if "characterActions" in v else [],
                snd1=a[0],
                vol1=a[1],
                snd2=b[0],
                vol2=b[1],
            )
            extras["eggs"].append(egg)
    # the character's reaction animations (frame sequences with voice lines and speech text) that the eggs trigger
    wanted = {"Cookie", "Taco", "Flower", "Duck1", "Duck2", "Duck3", "Duck4", "Duck5"}
    reactions, rclips = [], {}

    def reaction_clip(pid):
        if pid in rclips:
            return
        o, v = get(0, pid)
        if not v or "textures" not in v:
            return
        rclips[pid] = dict(
            id=pid,
            delays=list(v["delays"]["Array"]),
            wrap=v["wrapMode"],
            textures=[export_texture(*ptr(t, 0)) or "" if ptr(t, 0) else "" for t in v["textures"]["Array"]],
        )

    for o in lv.objects:
        if o["cls"] != 114:
            continue
        v = lv.read(o)[0]
        sp = ptr(v["m_Script"], 0)
        so, sv = get(*sp) if sp else (None, None)
        if not sv or sv.get("m_ClassName") != "SpriteAnimation":
            continue
        gname = lv.read(lv_by[v["m_GameObject"]["m_PathID"]])[0]["m_Name"]
        if gname not in wanted:
            continue
        cl = []
        for c in v["clip"]["Array"]:
            q = ptr(c, 0)
            if not q:
                cl.append(0)
                continue
            # a SpriteClip is a MonoBehaviour; its identity for "same clip as the last frame" is its game object
            _, cv = get(*q)
            cl.append(q[1])
            reaction_clip(q[1])
        reactions.append(
            dict(
                name=gname,
                delays=list(v["delays"]["Array"]),
                clips=cl,
                text=list(v["textToDisplay"]["Array"]),
                sounds=[export_audio(a) for a in v["sounds"]["Array"]],
            )
        )
    extras["reactions"] = reactions
    extras["rclips"] = list(rclips.values())
    # fireworks: the shooter in the scene and the rocket / burst prefabs it launches (prefabs live in sharedassets)
    fwlib, fwidx = [], {}

    def rng(r):
        return [r["min"], r["max"]]

    def fw_prefab(gpid):
        if gpid in fwidx:
            return fwidx[gpid]
        idx = len(fwlib)
        fwidx[gpid] = idx
        fwlib.append(None)
        _, g = get(1, gpid)
        troot = next(
            c["second"]["m_PathID"] for c in g["m_Component"]["Array"] if get(1, c["second"]["m_PathID"])[0]["cls"] == 4
        )
        out = []

        def walk(pid, parent):
            _, t = get(1, pid)
            _, gg = get(1, t["m_GameObject"]["m_PathID"])
            nd = dict(
                id=pid + 5000000,
                parent=parent,
                name=gg["m_Name"],
                pos=[t["m_LocalPosition"][k] for k in "xyz"],
                rot=[t["m_LocalRotation"][k] for k in "xyzw"],
                scale=[t["m_LocalScale"][k] for k in "xyz"],
                materials=[],
                hasEm=False,
                hasPa=False,
                hasPr=False,
                vel=[0, 0, 0],
                velWorld=False,
                velRnd=0,
                hasBody=False,
                drag=0,
                hasSpawn=False,
                spawn=dict(delay=[0, 0], amount=[0, 0], prefabs=[], all=False),
                destroy=-1.0,
                detach=False,
                rrAxis=-1,
                rrAmt=0,
                stop=-1.0,
                unparent=False,
                hasRing=False,
                ring=dict(amount=[0, 0], mag=[0, 0], size=[0, 0], energy=[0, 0], color=[1, 1, 1, 1], delay=0),
                toggle=False,
                sound="",
                soundVol=1,
            )
            have = set()
            for c in gg["m_Component"]["Array"]:
                co, cv = get(1, c["second"]["m_PathID"])
                if cv is None:
                    continue
                have.add(co["cls"])
                if co["cls"] == 26:
                    nd["materials"] = [
                        export_material(*ptr(m, 1)) or "" if ptr(m, 1) else "" for m in cv["m_Materials"]["Array"]
                    ]
                    nd["pr"] = pr_data(cv)
                elif co["cls"] == 15:
                    nd["em"] = em_data(cv)
                elif co["cls"] == 12:
                    nd["pa"] = pa_data(cv)
                elif co["cls"] == 54:
                    nd.update(hasBody=True, drag=cv["m_Drag"])
                elif co["cls"] == 82:
                    nd.update(sound=export_audio(cv["m_audioClip"]), soundVol=cv["m_Volume"])
                elif co["cls"] == 114:
                    sp = ptr(cv["m_Script"], 1)
                    _, sv = get(*sp) if sp else (None, None)
                    cn = sv.get("m_ClassName") if sv else None
                    if cn == "InitialVelocity":
                        nd.update(
                            vel=[cv["initialVelocity"][k] for k in "xyz"],
                            velWorld=bool(cv["worldSpace"]),
                            velRnd=cv["translationalMagnitudeRandomizationPercentage"],
                        )
                    elif cn == "InstantiateSetOfRandomAfterDelay":
                        nd.update(
                            hasSpawn=True,
                            spawn=dict(
                                delay=rng(cv["delay"]),
                                amount=rng(cv["amount"]),
                                all=bool(cv["allAtOnce"]),
                                prefabs=[fw_prefab(ptr(q, 1)[1]) for q in cv["prefabs"]["Array"] if ptr(q, 1)],
                            ),
                        )
                    elif cn == "DestroyAfterDelay":
                        nd.update(destroy=cv["delay"], detach=bool(cv["detachChildren"]))
                    elif cn == "RandomRotationAtStart":
                        nd.update(rrAxis=cv["axisToRandomize"], rrAmt=cv["randomizationAmount"])
                    elif cn == "StopEmittingParticleAfterDelay":
                        nd["stop"] = cv["delay"]
                    elif cn == "UnparentAtStart":
                        nd["unparent"] = True
                    elif cn == "EmitRingOfExpandingParticles":
                        nd.update(
                            hasRing=True,
                            ring=dict(
                                amount=rng(cv["amount"]),
                                mag=rng(cv["magnitudeOfExpansion"]),
                                size=rng(cv["size"]),
                                energy=rng(cv["energy"]),
                                color=[cv["color"][k] for k in "rgba"],
                                delay=cv["initialDelay"],
                            ),
                        )
                    elif cn == "EffectToggleActiveParticleReceiver":
                        nd["toggle"] = True
            nd["hasEm"] = nd["hasPa"] = nd["hasPr"] = {12, 15, 26} <= have
            out.append(nd)
            for ch in t["m_Children"]["Array"]:
                walk(ch["m_PathID"], nd["id"])

        walk(troot, 0)
        fwlib[idx] = dict(nodes=out)
        return idx

    shooters = []
    for o in lv.objects:
        if o["cls"] != 114:
            continue
        v = lv.read(o)[0]
        sp = ptr(v["m_Script"], 0)
        so, sv = get(*sp) if sp else (None, None)
        if not sv or sv.get("m_ClassName") != "FireworksShooter":
            continue
        shooters.append(
            dict(
                root=v["m_GameObject"]["m_PathID"],
                burstDelay=rng(v["delayBetweenBurst"]),
                burstAmount=rng(v["amountPerBurst"]),
                fireDelay=rng(v["delayBetweenFire"]),
                whistle=export_audio(v["whistleSound"]),
                whistleVol=v["whistleVolume"],
                prefabs=[fw_prefab(ptr(q, 0)[1]) for q in v["prefabs"]["Array"] if ptr(q, 0)],
            )
        )
    extras["fw"] = dict(shooters=shooters, lib=fwlib)
    # Echo only: on a win the sky lights fade to a night colour (NightMaterialFader), and back to day for the next game
    extras["night"] = dict(toNight=5.0, toDay=1.0, nodes=[])
    for o in lv.objects:
        if o["cls"] != 114:
            continue
        v = lv.read(o)[0]
        if "nightObjects" not in v:
            continue
        extras["night"]["toNight"], extras["night"]["toDay"] = v["fadeOutToNightSpeed"], v["fadeInToDaySpeed"]
        for q in v["nightObjects"]["Array"]:
            gid = ptr(q, 0)[1]
            for c in lv.read(lv_by[gid])[0]["m_Component"]["Array"]:
                co, cv = get(0, c["second"]["m_PathID"])
                if co["cls"] != 114:
                    continue
                sp = ptr(cv["m_Script"], 0)
                _, sv = get(*sp) if sp else (None, None)
                if sv and sv.get("m_ClassName") == "NightMaterialFader":
                    extras["night"]["nodes"].append(
                        dict(
                            id=gid,
                            colorName=cv["colorName"],
                            auto=bool(cv["autosetDayColor"]),
                            day=[cv["dayColor"][k] for k in "rgb"],
                            night=[cv["nightColor"][k] for k in "rgb"],
                        )
                    )
    # lightning bolts (Reaction and Sudoku): a particle chain from the emitter node to a target node, re-jittered every frame
    extras["bolts"] = []
    for o in lv.objects:
        if o["cls"] != 114:
            continue
        v = lv.read(o)[0]
        sp = ptr(v["m_Script"], 0)
        _, sv = get(*sp) if sp else (None, None)
        if sv and sv.get("m_ClassName") == "LightningBolt" and ptr(v["target"], 0):
            tg = get(*ptr(v["target"], 0))[1]["m_GameObject"]["m_PathID"]
            extras["bolts"].append(
                dict(id=v["m_GameObject"]["m_PathID"], target=tg, zigs=v["zigs"], speed=v["speed"], scale=v["scale"])
            )
    # lists, not dictionaries, so that Unity's JsonUtility can read the file
    json.dump(
        dict(
            nodes=nodes,
            extras=extras,
            materials=[
                dict({kk: vv for kk, vv in m.items() if kk != "textures"}, id=k, texture=m["texture"] or "")
                for k, m in materials.items()
            ],
            textures=[dict(t, id=k) for k, t in textures.items()],
        ),
        open(os.path.join(out, "scene.json"), "w"),
    )
    print(
        "%s: %d nodes, %d meshes, %d materials, %d textures"
        % (
            os.path.basename(os.path.dirname(os.path.dirname(data))),
            len(nodes),
            len(meshes),
            len(materials),
            len(textures),
        )
    )


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
