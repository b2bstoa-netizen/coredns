Core
====

Core, mevcut DPI/DNS motorunu modern bir Windows tray uygulamasi olarak paketler.

Uygulama yapisi
---------------

- Core.exe: Kullanici arayuzu ve sistem tepsisi uygulamasi.
- core-helper.exe: Sadece baslat/durdur sirasinda UAC isteyen yonetici yardimcisi.
- engine\core-engine.exe: Arka planda calisan paket motoru.
- engine\WinDivert.dll, WinDivert32.sys, WinDivert64.sys: Motorun ihtiyac duydugu WinDivert dosyalari.
- licenses\: Yeniden dagitim icin korunmasi gereken lisans dosyalari.

Davranis
--------

- Core.exe normal kullanici modunda acilir ve gizli simgeler alaninda kalir.
- Pencere kapatilinca uygulama kapanmaz; tepsiye geri doner.
- Start ve Stop islemleri core-helper.exe uzerinden yonetici izni ister.
- DNS profili degistirdikten sonra Start/Restart ile yeni profil uygulanir.
- "Start with Windows" secenegi HKCU Run anahtarina yalnizca Core.exe yolunu yazar.

DNS profilleri
--------------

- Yandex DNS - Alternative 5:
  -9 --dns-addr 77.88.8.8 --dns-port 1253 --dnsv6-addr 2a02:6b8::feed:0ff --dnsv6-port 1253

- Yandex DNS - TTL 5:
  -5 --set-ttl 5 --dns-addr 77.88.8.8 --dns-port 1253 --dnsv6-addr 2a02:6b8::feed:0ff --dnsv6-port 1253

- Yandex DNS - SuperOnline TTL 3:
  --set-ttl 3 --dns-addr 77.88.8.8 --dns-port 1253 --dnsv6-addr 2a02:6b8::feed:0ff --dnsv6-port 1253

- Yandex DNS - SuperOnline Basic:
  -5 --dns-addr 77.88.8.8 --dns-port 1253 --dnsv6-addr 2a02:6b8::feed:0ff --dnsv6-port 1253

- Manual DNS - Preset 5:
  -5

- Manual DNS - Preset 9:
  -9

- TTL 3 Only:
  --set-ttl 3

Kurulum
-------

- core_setup.exe yonetici izni ister.
- Dosyalari C:\Program Files\Core altina kurar.
- Start Menu kisayolu olusturur.
- Istenirse Desktop kisayolu olusturur.
- Programlar ve Ozellikler listesine Core kaldirma kaydi ekler.

Notlar
------

- Dosya, servis, UI, process ve metadata adlarinda Core adi kullanilir; stoa yalnizca publisher/imza bilgisidir.
- Acik kaynak lisanslari yasal dagitim icin korunur.
- Mevcut klasorde x86_64 dizini bos oldugu icin motor tek noktadan engine\core-engine.exe olarak paketlenir.
