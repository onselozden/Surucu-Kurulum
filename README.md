# Sürücü Kurulum

Windows'ta eksik sürücüleri Windows Update'ten bulup tek tıkla, sorusuz ve sessiz kuran küçük bir program.

Format sonrası ya da sürücüsü eksik bir bilgisayarda programı açın; eksik sürücüler kendiliğinden aranır ve listelenir. İstediklerinizi seçip **Kur**'a basın, gerisini program halleder.

## Neler yapar?

- Açılışta Windows Update'te kurulu olmayan sürücüleri arar
- Sürücüleri adı, sınıfı ve tarihiyle listeler (üretici ve model için fareyle satırın üzerine gelin)
- Seçilenleri tek tek indirip soru sormadan kurar
- Her sürücünün durumunu ve genel ilerlemeyi gösterir
- Gerekirse sonunda yeniden başlatmayı sorar
- Şirket ağında WSUS olsa bile doğrudan Windows Update'e bağlanır
- Beyaz / siyah tema

## Özellikler

- Tek dosya, kurulum gerektirmez (~60 KB)
- Yönetici izniyle çalışır (UAC)
- Windows 10 ve 11

## İndirme

**[Surucu-Kurulum.zip'i indir](https://github.com/onselozden/Surucu-Kurulum/releases/latest/download/Surucu-Kurulum.zip)**

Program imzasız olduğu için Windows "Bilinmeyen yayımcı" uyarısı verebilir: **Ek bilgi → Yine de çalıştır**.

## Derleme

Linux (Mono + mingw windres):

```
cd assets && x86_64-w64-mingw32-windres --preprocessor=cat -c 1254 -i app.rc -O res -o app.res && cd ..
mcs -target:winexe -codepage:utf8 -win32res:assets/app.res -resource:assets/logo96.png,logo96.png -r:System.Windows.Forms.dll -r:System.Drawing.dll -out:Surucu-Kurulum.exe src/SurucuKurulum.cs
```

## Hazırlayan

Önsel Özden

## Güncelleme
Program açılınca yeni sürüme kendisi bakar. Yeni sürüm varsa sağ üstte mavi **Güncelle** düğmesi çıkar; basınca indirir, kendini yeniler ve yeniden açılır.
