import os
os.chdir(r'C:\Users\DavidLnv\Desktop\IsoLab\GestionCamping\GestionCamping')
BS = chr(92)
PUA = lambda c: 0xE000 <= ord(c) <= 0xF8FF

# 1) Iconos escritos literalmente en .cs -> escape \uXXXX (legible y seguro)
for raiz, _, ficheros in os.walk('.'):
    if 'obj' in raiz or 'bin' in raiz:
        continue
    for f in ficheros:
        if f.endswith('.cs'):
            ruta = os.path.join(raiz, f)
            s = open(ruta, encoding='utf-8').read()
            t = ''.join(BS + 'u%04X' % ord(c) if PUA(c) else c for c in s)
            if t != s:
                open(ruta, 'w', encoding='utf-8').write(t)
                print('escapado', ruta)

