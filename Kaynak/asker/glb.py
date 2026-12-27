""".glb dosyasını okur."""
import json,struct,numpy as np
T={5121:'u1',5123:'<u2',5125:'<u4',5126:'<f4',5120:'i1',5122:'<i2'}; W={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4,'MAT4':16}
class Glb:
    def __init__(s,p):
        d=open(p,'rb').read(); n=struct.unpack('<I',d[12:16])[0]; s.j=json.loads(d[20:20+n]); s.b=memoryview(d)[28+n:]
    def acc(s,i):
        a=s.j['accessors'][i]; v=s.j['bufferViews'][a['bufferView']]; t=np.dtype(T[a['componentType']]); w=W[a['type']]
        o=v.get('byteOffset',0)+a.get('byteOffset',0); st=v.get('byteStride',0) or t.itemsize*w
        raw=np.frombuffer(s.b,np.uint8,st*(a['count']-1)+t.itemsize*w,o)
        if st==t.itemsize*w: r=np.frombuffer(raw.tobytes(),t).reshape(-1,w)
        else: r=np.lib.stride_tricks.as_strided(raw,(a['count'],t.itemsize*w),(st,1)).copy().view(t).reshape(-1,w)
        return r
    def image(s,i):
        v=s.j['bufferViews'][s.j['images'][i]['bufferView']]; o=v.get('byteOffset',0); return bytes(s.b[o:o+v['byteLength']])
