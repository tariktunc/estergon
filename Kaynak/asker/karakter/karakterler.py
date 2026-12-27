"""Karakter tablosu: yeni karakter tek satırla eklenir. Doku yerleri kaynağın kendi kaplamasındadır (0-1, sol üst köşeden); malzeme sıra numarasıyladır."""
from kaynak import mixamo, numarali, ue

# dosya: ham klasördeki yeri          kok: dosyada birkaç karakter varsa adının parçası     iskelet: kemik eşlemesi
# at: hiç alınmayan malzemeler        tasi: malzeme -> kaydırma, ölçek, ölçeğin ortası (metre, kaynağın pozunda)   ayar: poz.giydir seçenekleri
# uzak: altındaki kumaşa giren zırh parçası (malzeme, x, y, metre) kolundan dışarı alınır
# kumas: kamuflajlı kıyafet adalarının birer noktası    ten: kendi renginde kalan adalar   cam: parlak kalan malzemeler
# zirh: koyu takım tonuna boyanan adalar (yelek ve kask kendiliğinden bulunur; zirh_mal yalnız bu malzemelerde arar)   notr: nötr koyu kalanlar
# kolluk: takım bandının üstüne çizildiği kol parçası    cikar: ağdan atılan parçalar (kabartma amblem)    bant: bandın omuzdan dirseğe yeri
# sil: üstü kapatılan yazı, amblem ve bayraklar (malzeme, x0, y0, x1, y1)
# bolge: (malzeme, 'kumas' | 'zirh' | 'ten' | 'notr', açıklık çarpanı, kaplamadaki çokgenler...); çokgen yoksa malzemenin tamamı; sonraki öncekini örter
# kamuflaj: kamuflajı elle çizilen düz kumaş malzemeleri    gri: kendi renginde kalanlar griye çekilir    desen: kumaşın kendi deseninin gücü
# bant_kol: bandın çizildiği yerde en az kol ağırlığı (gövdeye taşmasın)
# bol: diz, dirsek ve kasık çevresinde bundan uzun kenarlar bölünür (metre)
# sirt: bu derinlikten (metre) gerideki çanta bu oranda inceltilir
# nokta: silinen parlak perçinlerin çapı (göz)
# ayar: bas (başın büyüklüğü), ayak_en (botun eni), ayak_ic (botun içeri kayması, metre)
# bilek: bilek ekleminin parmaklara doğru kaydırılması (metre)
# kok=None: FBX'ten çevrilen dosya; doku: malzeme adı -> kaplama dosyaları   atla: alınmayan parçalar
def kap(yer, *a): return {m: dict(zip(('renk', 'normal', 'puruz', 'ao'), [x and x[:len(x) - len(x.lstrip('-~'))] + yer + x.lstrip('-~') for x in y])) for m, *y in a}


def dik(x0, y0, x1, y1): return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]
KOL1 = [(.36, .165), (.40, .20), (.45, .168), (.45, .105), (.50, .108), (.555, .062), (.635, .065), (.635, .085), (.72, .10), (.70, .30), (.40, .30), (.36, .22)]
KOL2 = [(.49, .765), (.57, .80), (.60, .76), (.615, .80), (.62, .85), (.67, .87), (.73, .86), (.71, .97), (.45, .97), (.43, .80)]

BOT = [[(.665, .06), (.755, .09), (.72, .20), (.71, .29), (.608, .285), (.625, .235), (.638, .20), (.64, .13)], [(.365, .32), (.40, .35), (.42, .44), (.465, .535), (.37, .555), (.29, .385), (.30, .36)], dik(.405, .305, .60, .43), dik(.768, .19, .957, .318), dik(.60, .30, .705, .432), dik(.64, .435, .695, .535), dik(.31, .865, .42, 1), dik(.405, .905, .47, 1)]


KARAKTER = {
    'tolga': dict(dosya='k1-operator/operator.glb', kok='', iskelet=mixamo, at=(2,), bol=.022, bant_kol=.2, sirt=(-.13, .5), cikar=[(0, .4845, .0741), (0, .5927, .2515), (0, .7665, .3464)], ayar=dict(ayak_en=.88, ayak_ic=.012), kumas=[(0, .07, .19), (0, .237, .166), (0, .625, .124), (0, .863, .155), (0, .915, .414), (0, .066, .807), (0, .206, .818), (0, .335, .787)],
                  ten=[(1, .82, .25), (1, .625, .26), (1, .64, .40)], notr=[(1, .16, .24)], sil=[(1, .234, .664, .258, .700), (1, .317, .828, .335, .842), (1, .165, .972, .182, .992), (1, .300, .967, .316, .992), (1, .650, .690, .672, .714), (1, .674, .690, .704, .706), (1, .674, .724, .704, .747), (1, .710, .694, .728, .711), (1, .541, .463, .567, .491)]),
    'yaman': dict(dosya='k3-taktik/taktik.glb', kok='', iskelet=mixamo, tasi={6: ((0, -.195, 0), (1, .87, 1), (0, 1.64, 0))}, zirh_mal=(3, 5), kumas=[(4, .1, .15), (4, .1, .42), (4, .45, .2), (4, .85, .15), (4, .6, .8)],
                  ten=[(0, .72, .9), (0, .09, .92), (0, .24, .92)], sil=[(4, .074, .208, .128, .263), (4, .076, .323, .126, .375), (4, .841, .486, .862, .504)]),
    'tunga': dict(dosya='k6-uclu/uclu.glb', kok='_R_', iskelet=numarali, ayar=dict(ayak_ic=.005), cam=(3,), kumas=[(4, .13, .1), (4, .7, .2)], zirh=[(4, .29, .45)], notr=[(4, .79, .41)], uzak=[(4, .05, .79, .012), (4, .67, .76, .012)], cikar=[(4, .9573, .7849)], sil=[(4, .688, .503, .727, .537)]),
    'barlas': dict(dosya='k6-uclu/uclu.glb', kok='_S_', iskelet=numarali, ayar=dict(ayak_ic=.005), cam=(0,), bant=(.28, .68), kolluk=[(2, .6165, .2128), (2, .48, .8992)], notr=[(2, .59, .49)], cikar=[(2, .1882, .9769)], kumas=[(2, .18, .08), (2, .5, .2)], sil=[(2, .172, .740, .215, .790)]),
    'toygar': dict(dosya='k6-uclu/uclu.glb', kok='_A_', iskelet=numarali, ayar=dict(ayak_ic=.005), cam=(0,), bant=(.28, .68), kolluk=[(1, .6165, .2128), (1, .48, .8992)], cikar=[(1, .1882, .9769)], kumas=[(1, .18, .08), (1, .5, .2)], sil=[(1, .172, .740, .215, .790)]),
    'cakir': dict(dosya='k5-modular/acik/FBX/SKM_Character.fbx', kok=None, iskelet=ue, atla=('SKM_Patch_Back', 'SKM_Patch_Flag_Cap', 'Teeth_UP', 'Teeth_Down', 'Eyelashes'), at=(3,), desen=.3, bant_kol=.5, ayar=dict(ayak_ic=.011), kumas=[], bolge=[(7, 'kumas', 1), (12, 'kumas', .5, dik(0, .295, 1, 1)), (11, 'zirh', 1), (0, 'zirh', 1), (6, 'ten', 1), (2, 'ten', 1), (13, 'ten', 1), (10, 'notr', 1), (1, 'notr', 1)],
                  sil=[(12, .038, .345, .124, .392), (12, .300, .350, .384, .398)],
                  doku=kap('k5-modular/acik/PBR_Textures/', *[(m, f'{y}_{r}BaseColor.png', f'{y}_Unity_Normal.png', f'{y}_Roughness.png') for m, y, r in (('M_Cap', 'Cap/T_Cap', 'Bege_'), ('M_Holster_Hard', 'Holdster_Hard/M_Holster_Hard', 'Bege_'), ('M_Eyeball', 'Body/T_Eyeball', ''), ('M_Sclera', 'Body/T_Sclera', ''), ('M_Head', 'Body/T_Head', ''), ('M_Drops_Tactical', 'Drops/T_Drops_Tactical', 'Bege_'), ('M_Jeans', 'Jeans/T_Jeans', 'Bege_'))],
                      ('M_Bulletproof_Light', 'Bulletproof/T_Bulletproof_Bege_BaseColor.png', 'Bulletproof/T_Bulletproof_Light_Unity_Normal.png', 'Bulletproof/T_Bulletproof_Light_Roughness.png'), ('M_Shirt_RolledUp', 'Shirt_RolledUp/T_Shirt_RolledUp_Blue_BaseColor.png', 'Shirt_RolledUp/T_Shirt_RolledUp_Unity_Normal.png', 'Shirt_RolledUp/T_Shirt_RolledUp_Roughness.png'),
                      ('M_Pistol', 'Weapon/Pistol_BaseColor.png', None, None), ('M_Quantum_Arms', 'Arms/T_Quantum_Basemesh_Arms_BaseColor.1003.png', '~Arms/T_Quantum_Basemesh_Arms_Normal.1003.png', 'Arms/T_Quantum_Basemesh_Arms_Roughness.1003.png'))),
    'alpagut': dict(dosya='k7-renegade/acik/Assets/Sci_Fi_Character_08/Mesh/Sci_Fi_Character_08.FBX', kok=None, iskelet=ue, atla=tuple('Sci_Fi_Character_08_' + a for a in ('Head_02', 'Head_02_Details', 'Hat_01', 'Hat_02', 'Bag_02', 'Bag_03', 'Shoes_Details_02')), ayar=dict(bas=1.16, ayak_en=.9, ayak_ic=.012), nokta=15, bant_kol=.8, kumas=[], bolge=[(0, 'kumas', .42), (0, 'kumas', 1, KOL1, KOL2, dik(.10, .53, .25, .66), [(.71, .58), (.99, .55), (.95, .62), (1, .63), (.87, .84), (.84, .84), (.73, .63)]),
                        (0, 'zirh', 1, [(.07, .375), (.27, .375), (.285, .415), (.31, .43), (.31, .528), (.07, .528)], dik(.36, 0, .56, .062), [(.36, .06), (.52, .06), (.50, .10), (.45, .10), (.45, .08), (.40, .11), (.36, .10)], [(.545, .65), (.70, .65), (.70, .765), (.50, .765), (.50, .705), (.545, .70)]), (0, 'notr', 1, dik(.20, .20, .34, .31), dik(.05, .88, .17, 1), dik(0, 0, .16, .15), dik(.18, .66, .30, .80), dik(.76, .30, .90, .49), dik(.37, .55, .51, .68), dik(.80, .84, .90, 1), *BOT)],
                    doku=kap('k7-renegade/acik/Assets/Sci_Fi_Character_08/Textures/', *[(m, f'{m}/{y}_{m}_Albedo_01.tga', f'{m}/{y}_{m}_Normals.tga', f'-{m}/{y}_{m}_Metallic.tga', f'{m}/{y}_{m}_Ao.tga') for m, y in (('Body', 'Sci_Fi_Character_08'), ('Details', 'Sci_Fi_Character_08'), ('Head', 'Sci_FI_Character_08'))])),
    'demirkan': dict(dosya='k12-siborg/acik/CyborgCop.fbx', kok=None, iskelet=mixamo, bilek=.042, kamuflaj=(0,), gri=True, cikar=[(2, .9644, .8065), (2, .9596, .4964), (2, .7612, .6778)], kumas=[], bolge=[(0, 'kumas', .9), (1, 'ten', .45), (5, 'zirh', 1), (4, 'zirh', 1), (3, 'kumas', .5, dik(0, .22, .195, 1), dik(.22, .40, .365, .66), dik(.2, .70, .36, .98))],
                     sil=[(2, .715, .558, .747, .628), (2, .749, .568, .775, .617), (1, .441, .428, .459, .447), (1, .494, .640, .512, .659), (1, .455, .297, .492, .335), (1, .75, .905, .78, .95)],
                     doku=kap('k12-siborg/acik/textures/', *[(m, y + '_Base_color.png', y + '_Normal_OpenGL.png', y + '_Roughness.png') for m, y in (('Body2', 'Body'), ('Headgear', 'headgear'), ('Gear', 'gear'), ('Gear2', 'Gear_2'), ('VestAndBelt', 'Vest_and_Belt'), ('Boot', 'Boot'))], ('Hood', None, None, None))),
}
