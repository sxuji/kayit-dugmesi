# kayıt düğmesi

obs ile ekran kaydını tek düğmeyle başlatıp durduran küçük bir windows aracı. düğme ekranda hep üstte durur ama kayda girmez.

![kayıt düğmesinin dört hâli](gorunum.png)

- obs kapalıysa açar ve kaydı başlatır, açıksa kısayolla başlatır.
- geçen süreyi gösterir, kayıt bitince dosyanın adını yazar.
- klasör simgesi son kaydı gösterir.
- durdurunca ya da pencereyi kapatınca obs da kapanır.

## kurulum

windows 10 (2004 ve sonrası) ya da 11 ve [obs studio](https://obsproject.com) gerekir. hazır exe yok, kendin derliyorsun; ek program istemez.

1. klasörleri böyle diz:

```
kanalim/
├── araclar/
│   ├── obs-kayit-durdur.ps1
│   └── kayit-dugmesi/      → bu depo
└── cekim/
    └── radar/              → kayıtlar buraya düşer
```

`obs-kayit-durdur.ps1` bu depoda duruyor, bir üst klasöre taşı.

2. obs'te `YZ-Kanal` adında bir profil ve aynı adda bir sahne koleksiyonu aç.
3. o profilde kayıt yolunu `cekim/radar`, kayıt biçimini `mkv` yap.
4. kısayolları ver: kaydı başlat `ctrl+alt+shift+f9`, kaydı durdur `ctrl+alt+shift+f10`.
5. `derle.cmd` dosyasına çift tıkla. `Kayit Dugmesi.exe` aynı klasörde oluşur.

başka klasör ya da profil adı istiyorsan `KayitDugmesi.cs` içindeki `Radar`, `ObsKlasor` ve `ObsArg` satırlarını, betikte de `$recDir` satırını değiştir.

## lisans

MIT
