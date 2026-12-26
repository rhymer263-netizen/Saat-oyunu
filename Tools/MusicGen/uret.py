"""Oyunun bütün müziklerini üretir: python3 uret.py çıktı_klasörü [parça adı ...]
Her parça için .ogg (oyuna girer: Assets/Resources/Music), .wav ve .mp3 (dinlemek için) yazar."""
import sys,os,importlib
from concurrent.futures import ProcessPoolExecutor
PARCALAR=['mahalle','carsi','kadikoy','bagdat','nisantasi','menu','kovalamaca']
def uret(a):
    ad,out=a; s,L=importlib.import_module(ad).make(); s.render(L,os.path.join(out,ad),loop=True)
if __name__=='__main__':
    out=os.path.abspath(sys.argv[1]); os.makedirs(out,exist_ok=True)
    with ProcessPoolExecutor(3) as ex: list(ex.map(uret,[(p,out) for p in (sys.argv[2:] or PARCALAR)]))
