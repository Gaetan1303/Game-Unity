"""Découpe la planche d'animation en 28 poses -> PNG 832x1216 (fond vert) + 28 workflows ComfyUI (True-Perso-Unity + OpenPose Preprocessor)."""
import json, copy, os, re
from PIL import Image, ImageDraw

SHEET = "/mnt/user-data/uploads/1796059011816_image.png"
ROWS = {1: (48, 290), 2: (308, 561), 3: (566, 791), 4: (797, 1024)}
# (n°, slug, libellé, rang, x0, x1, tags de pose, tags arme)
CELLS = [
 (1,"idle","Idle",1,285,455,"standing, front view, relaxed stance, arms at sides","(holding a longsword lowered at his side:1.2)"),
 (2,"marche_1","Marche 1",1,455,580,"walking, side view, facing right, mid stride, contact pose, right foot forward","no weapon"),
 (3,"marche_2","Marche 2",1,580,695,"walking, side view, facing right, passing pose, one foot lifted","no weapon"),
 (4,"marche_3","Marche 3",1,695,805,"walking, side view, facing right, mid stride, contact pose, left foot forward","no weapon"),
 (5,"marche_4","Marche 4",1,805,945,"walking, side view, facing right, passing pose, other foot lifted","no weapon"),
 (6,"course","Course",1,945,1150,"running, side view, facing right, leaning forward, dynamic motion","no weapon"),
 (7,"saut","Saut",1,1150,1352,"jumping, mid-air, side view, facing right, knees bent","(holding a longsword in right hand:1.1)"),
 (8,"reception","Réception",1,1352,1536,"landing, crouching, one hand on the ground, side view, facing right","(holding a longsword:1.1)"),
 (9,"garde","Garde",2,20,235,"guard stance, wide stance, front view, both hands on hilt","(holding a longsword upright in front:1.2)"),
 (10,"parade","Parade",2,240,440,"parrying, wide stance, three-quarter view, both hands on hilt","(holding a longsword diagonally in front:1.2)"),
 (11,"esquive","Esquive",2,450,620,"dodging, leaning back, side step, dynamic pose","(holding a longsword low behind:1.1)"),
 (12,"attaque1_taille","Attaque 1 : taille horizontale",2,620,885,"lunging forward, wide stance, side view, facing right, dynamic action pose, both hands on hilt","(swinging a longsword horizontally:1.3)"),
 (13,"attaque2_diagonale","Attaque 2 : diagonale",2,885,1090,"lunging, wide stance, three-quarter view, dynamic action pose","(slashing a longsword diagonally downward:1.3)"),
 (14,"attaque3_estoc","Attaque 3 : estoc",2,1090,1330,"lunging stab, wide stance, side view, facing right, arm extended","(thrusting a longsword forward:1.3)"),
 (15,"attaque_lourde","Attaque lourde",2,1330,1536,"wide stance, front view, arms raised, about to slam down","(raising a longsword overhead with both hands:1.3)"),
 (16,"incantation","Incantation",3,5,232,"one arm extended forward, open palm facing forward, wide stance, focused expression","no weapon"),
 (17,"charge_magie","Charge magie",3,244,410,"hand clenched near chest, leaning slightly forward, side view, facing right, focused expression","no weapon"),
 (18,"lancement_sort","Lancement sort",3,410,615,"arm thrust forward with open palm, wide stance, three-quarter view","no weapon"),
 (19,"projectile","Projectile",3,615,800,"arm fully extended forward, open palm, lunging, side view, facing right","no weapon"),
 (20,"explosion_magique","Explosion magique",3,800,1100,"crouching, one arm raised, dynamic action pose","no weapon"),
 (21,"bouclier_magique","Bouclier magique",3,1105,1270,"raising one arm forward palm out, braced stance, three-quarter view","no weapon"),
 (22,"attaque_epee_magie","Attaque épée + magie",3,1276,1536,"lunging, one hand extended forward with open palm, side view, facing right, dynamic action pose","(longsword held low behind in the other hand:1.2)"),
 (23,"parade_magique","Parade magique",4,25,185,"defensive stance, one hand raised palm out, braced, three-quarter view","no weapon"),
 (24,"recuperation","Récupération",4,256,490,"recovering, catching breath, leaning forward, side view","(holding a longsword lowered:1.1)"),
 (25,"degats","Dégâts",4,531,700,"taking damage, recoiling, leaning back, pained expression, side view, facing right","no weapon"),
 (26,"chute","Chute",4,725,1010,"fallen, lying on the ground, collapsed, side view","no weapon"),
 (27,"relevement","Relèvement",4,1016,1232,"getting up, kneeling on one knee, one hand on the ground, side view, facing right","no weapon"),
 (28,"victoire","Victoire",4,1296,1470,"victory pose, one fist raised, confident smirk, front view","(holding a longsword lowered in the other hand:1.0)"),
]
FX = {
 "incantation": "(casting a spell:1.2), (glowing purple magic in the open palm:1.3), (small magic circle in front of the palm:1.1), (purple energy swirling around the arm:1.1)",
 "charge_magie": "(charging magic energy:1.2), (glowing purple orb in the clenched hand:1.3), (purple energy gathering around the fist:1.2)",
 "lancement_sort": "(casting a spell:1.2), (glowing purple magic circle in front of the open palm:1.3), (purple energy:1.1)",
 "projectile": "(firing a magic bolt from the open palm:1.3), (purple energy beam leaving the hand:1.2), (glowing purple hand:1.2)",
 "explosion_magique": "(purple magic energy erupting around him:1.2), (purple crystal shards:1.1)",
 "bouclier_magique": "(glowing purple magic shield circle in front of his raised hand:1.3), (rune circle:1.2)",
 "attaque_epee_magie": "(glowing purple magic in the extended open palm:1.3), (purple energy trail:1.1)",
 "parade_magique": "(glowing purple magic shield circle in front of his raised hand:1.3), (rune circle:1.2)",
}
LAND = {}   # poses larges -> toile paysage
W, H = 832, 1216; GREEN = (0, 255, 0)
sheet = Image.open(SHEET).convert("RGB")
# --- efface les pastilles de titre (rectangles sombres) avant découpe
import numpy as np, cv2
_a = np.asarray(sheet).copy()
_dark = (_a.max(axis=2) < 110).astype(np.uint8)
_n, _cc, _st, _ = cv2.connectedComponentsWithStats(_dark, connectivity=8)
_painted = 0
for _i in range(1, _n):
    x, y, w_, h_, ar = _st[_i]
    if 22 <= h_ <= 28 and 60 <= w_ <= 280 and ar / (w_ * h_) > 0.4:
        _a[max(y-7,0):y+h_+7, max(x-7,0):x+w_+7] = (0, 255, 0); _painted += 1
sheet = Image.fromarray(_a); print("pastilles effacées:", _painted)
os.makedirs("frames/poses", exist_ok=True)
thumbs = Image.new("RGB", (7 * 170, 4 * 250), (40, 40, 40)); td = ImageDraw.Draw(thumbs)
for k, (n, slug, label, r, x0, x1, ptags, wtags) in enumerate(CELLS):
    y0, y1 = ROWS[r]; crop = sheet.crop((x0, y0, x1, y1))
    land = crop.width / crop.height >= 1.0
    LAND[slug] = land
    CW, CH = (1216, 832) if land else (832, 1216)
    s = min((CW - 66) / crop.width, (CH - 52) / crop.height)
    c = crop.resize((int(crop.width * s), int(crop.height * s)), Image.LANCZOS)
    canvas = Image.new("RGB", (CW, CH), GREEN)
    canvas.paste(c, ((CW - c.width) // 2, CH - 40 - c.height))
    canvas.save(f"frames/poses/{n:02d}_{slug}.png")
    t = canvas.copy(); t.thumbnail((170, 250)); thumbs.paste(t, ((k % 7) * 170, (k // 7) * 250)); td.text(((k % 7) * 170 + 4, (k // 7) * 250 + 4), f"{n} {slug}", fill=(255, 255, 255))
thumbs.save("frames/planche_frames.png")

# ---------- workflows
base = json.load(open("/mnt/user-data/uploads/True-Perso-Unity.json"))
POSE_BLOCK = "full body, standing, A-pose, arms slightly away from the body, hands open and empty, legs slightly apart, front view, facing viewer, symmetrical pose"
NEG_REMOVE = ["(cape:1.3), (cloak:1.3), ", "sword, weapon, holding object, crossed arms, arms behind back, hands in pockets, overlapping limbs, legs crossed, side view, back view, three-quarter view, multiple views, "]
NEG_COMMON = "multiple views, split screen, motion lines, (giant sword:1.5), (oversized sword:1.5), (huge blade:1.4), (greatsword:1.3), (deformed legs:1.4), (extra legs:1.4), (twisted legs:1.3), (bad leg anatomy:1.3), (mismatched boots:1.2), (gray pants:1.1), (box:1.4), (crate:1.4), (pedestal:1.3), (platform:1.3), (object under foot:1.2), "
NEG_FX = "magic circle, glowing effects, energy, aura, particles, sparkles, magic, spell, glowing hand, "
NEG_ADD = NEG_COMMON + NEG_FX
NEG_ADD_IDLE = "multiple views, split screen, magic circle, glowing effects, energy, aura, particles, motion lines, sparkles, "
pos0 = [n for n in base["nodes"] if n["id"] == 2][0]["widgets_values"][0]
neg0 = [n for n in base["nodes"] if n["id"] == 3][0]["widgets_values"][0]
assert POSE_BLOCK in pos0 and "no weapon" in pos0 and all(x in neg0 for x in NEG_REMOVE)
for n, slug, label, r, x0, x1, ptags, wtags in CELLS:
    w = copy.deepcopy(base)
    if slug == "idle":   # idle validé : prompt inchangé
        pos = pos0.replace(POSE_BLOCK, "full body, " + ptags).replace("no weapon", wtags).strip()
    else:
        if wtags != "no weapon": wtags += ", (normal sized longsword, blade length about the length of the arm:1.1)"
        extra = (", " + FX[slug]) if slug in FX else ""
        pos = pos0.replace(POSE_BLOCK, "full body, " + ptags + extra + ", (black pants:1.1), (symmetrical silver leg armor on both legs:1.1)").replace("no weapon", wtags).strip()
    neg = neg0
    for x in NEG_REMOVE: neg = neg.replace(x, "")
    neg = ((NEG_ADD_IDLE if slug == "idle" else (NEG_COMMON if slug in FX else NEG_ADD)) + neg).strip()
    if slug == "victoire": neg = neg.replace("(smile:1.2), ", "")
    w["id"] = f"f{n:02d}00000-0000-4000-8000-{n:012d}"
    for nd in w["nodes"]:
        i = nd["id"]
        if i == 2: nd["widgets_values"] = [pos]; nd["widgets_values_named"] = {"text": pos}
        elif i == 3: nd["widgets_values"] = [neg]; nd["widgets_values_named"] = {"text": neg}
        elif i == 4:
            fn = f"{n:02d}_{slug}.png"; nd["widgets_values"] = [fn, "image"]; nd["widgets_values_named"] = {"image": fn, "upload": "image"}
            nd["outputs"][0]["links"] = [7]; nd["title"] = f"Pose : {label}"
        elif i == 7 and LAND[slug]:
            nd["widgets_values"] = [1216, 832, 2]; nd["widgets_values_named"] = {"width": 1216, "height": 832, "batch_size": 2}
        elif i == 6:
            nd["widgets_values"] = [0.95, 0.0, 0.85]; nd["widgets_values_named"] = {"strength": 0.95, "start_percent": 0.0, "end_percent": 0.85}
            [x for x in nd["inputs"] if x["name"] == "image"][0]["link"] = 25
        elif i == 13: p = f"GameUnity/characters/hero/frames/{n:02d}_{slug}"; nd["widgets_values"] = [p]; nd["widgets_values_named"] = {"filename_prefix": p}
        elif i == 14: p = f"GameUnity/characters/hero/frames/{n:02d}_{slug}_raw"; nd["widgets_values"] = [p]; nd["widgets_values_named"] = {"filename_prefix": p}
    w["nodes"] += [
     {"id": 17, "type": "OpenposePreprocessor", "pos": [350, 1000], "size": [320, 200], "flags": {}, "order": 1, "mode": 0,
      "inputs": [{"name": "image", "type": "IMAGE", "link": 7}],
      "outputs": [{"name": "IMAGE", "type": "IMAGE", "links": [25, 26]}, {"name": "POSE_KEYPOINT", "type": "POSE_KEYPOINT", "links": None}],
      "properties": {"Node name for S&R": "OpenposePreprocessor"}, "widgets_values": ["enable", "enable", "disable", 1024, "enable"], "title": "Squelette OpenPose (extrait de la pose)"},
     {"id": 18, "type": "PreviewImage", "pos": [700, 1000], "size": [260, 300], "flags": {}, "order": 2, "mode": 0,
      "inputs": [{"name": "images", "type": "IMAGE", "link": 26}], "outputs": [], "properties": {"Node name for S&R": "PreviewImage"}, "widgets_values": [], "title": "Aperçu du squelette"}]
    w["links"] = [l for l in w["links"] if l[0] != 7] + [[7, 4, 0, 17, 0, "IMAGE"], [25, 17, 0, 6, 3, "IMAGE"], [26, 17, 0, 18, 0, "IMAGE"]]
    w["last_node_id"] = 18; w["last_link_id"] = 26
    # contrôle de cohérence
    ids = {nd["id"]: nd for nd in w["nodes"]}
    for lid, o, os_, t, ts, ty in w["links"]:
        assert any(lid in (out.get("links") or []) for out in ids[o]["outputs"]), lid
        assert any(inp.get("link") == lid for inp in ids[t]["inputs"]), lid
    json.dump(w, open(f"frames/hero_frame_{n:02d}_{slug}.json", "w"), ensure_ascii=False)
print("OK", len(CELLS), "poses + workflows")
