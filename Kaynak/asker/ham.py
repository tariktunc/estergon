"""Çıkarılan ağı ve dokuları arac programının okuduğu ikili biçime çevirir."""
# npz -> ham ikili (araç okur): int nv, nf; konum, normal, uv, [kemik u8x4, ağırlık f32x4], yüz
import sys,numpy as np,struct,cv2
D=sys.argv[1]
for n in ('soldier','soldier-rigged'):
    z=np.load(f'{D}/{n}.npz'); f=open(f'{D}/{n}.ham','wb'); sk='joints_0' in z
    f.write(struct.pack('<3i',len(z['position']),len(z['faces']),int(sk)))
    for k in ('position','normal','texcoord_0'): f.write(z[k].astype('<f4').tobytes())
    if sk: f.write(z['joints_0'].astype('u1').tobytes()); f.write(z['weights_0'].astype('<f4').tobytes())
    f.write(z['faces'].astype('<i4').tobytes()); f.close()
for k in ('renk','normal','orm'): im=cv2.imread(f'{D}/soldier_{k}.jpg'); print(im.shape,im.reshape(-1,3).mean(0)); im.tofile(f'{D}/soldier_{k}.bgr')
