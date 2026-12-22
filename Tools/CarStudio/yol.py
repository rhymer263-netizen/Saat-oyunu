"""Ara dosyaların yeri: CARTMP verilmezse Tools/CarStudio/gecici (repoya girmez)."""
import os
BURASI = os.path.dirname(os.path.abspath(__file__))
GECICI = os.environ.get('CARTMP') or os.path.join(BURASI, 'gecici')
TMP, OUT = os.path.join(GECICI, 'ag'), os.path.join(GECICI, 'toon')      # gövde ağları / katmanlar ve boyanmış resimler
for _d in (TMP, OUT): os.makedirs(_d, exist_ok=True)
