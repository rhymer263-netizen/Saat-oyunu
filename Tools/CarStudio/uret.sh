#!/bin/bash
# Araçları çizer ve oyuna yazar: bash Tools/CarStudio/uret.sh [araç...]   (verilmezse hepsi)
# K: çizgi kalitesi (2 = son hâl, .75 = hızlı deneme), H: gövde ağının sıklığı (küçük = daha düzgün)
set -e
cd "$(dirname "$0")"; export K=${K:-2}; H=${H:-.8}
A=("$@"); [ ${#A[@]} -eq 0 ] && A=($(python3 -c "import paint; print(' '.join(paint.PAL))"))
for a in "${A[@]}"; do
  g=on34,yan,on,arka34; [ "$a" = sansiker_75 ] && g=on34,yan,ust,arka34
  python3 toon.py "$a" "$H" "$g" > /dev/null
  python3 paint.py "$a" "$g"
  python3 aktar.py "$a"
done
