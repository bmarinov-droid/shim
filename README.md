# HV Generator Tester (C# / Windows 11)

Това е **C# WinForms приложение** за Windows 11 за тест на високоволтов рентгенов генератор и изпращане на B1 команда по RS-232.

## Какво включва

- Визуални полета за основните параметри:
  - `kV`
  - `mA`
  - `Exposure Time (ms)`
  - `mAs` (изчислява се автоматично)
- Полета за останалите параметри от B1 командата:
  - Tube Select
  - Technique Select
  - Program Number
  - AEC Flag
  - Film Sensitivity
  - Density
  - AEC Region
  - Focus Select
- Секция с картинки/икони за параметрите.
- Генериране на ASCII B1 payload + Hex визуализация.
- Изпращане към сериен порт с фиксирани настройки:
  - **Baud rate:** 4800
  - **Data bits:** 8
  - **Parity:** Even
  - **Stop bits:** 1
  - **Flow control:** None

## B1 Command – 39-байтова ASCII структура

Приложението генерира следната структура:

1. Manufacturer Code: `01`
2. Mode: `0`
3. Tube Select: `0/1/2`
4. Technique Select: `1..7`
5. Film Related Code: `00000000`
6. Tube Voltage (kV): 4 ASCII (`0040..0150`)
7. Tube Current (mA): 4 ASCII
8. Exposure Time (ms): 4 ASCII
9. Program Number: 4 ASCII
10. AEC Flag: `0/1`
11. Film Sensitivity: `0/1/2`
12. Density: `1..7`
13. AEC Region: `1/2/3/4/8`
14. ID Code: `00`
15. Focus Select: `0000` (Small) / `1000` (Large)

---

## Как да го пробваш на Windows 11

### 1) Build и старт

```bash
dotnet build
```

```bash
dotnet run
```

### 2) Свързване на RS-232

- Ако компютърът няма физически COM порт, ползвай USB-to-RS232 адаптер.
- Отвори **Device Manager → Ports (COM & LPT)** и виж на кой `COMx` е адаптерът.
- В приложението натисни **„Обнови COM“** и избери порта.

### 3) Тест с loopback (без генератор)

Най-лесен начален тест:
- Постави loopback на адаптера (свържи TX към RX).
- Натисни **„Генерирай B1 команда“**.
- Натисни **„Изпрати към генератор“**.
- Трябва да излезе зелен статус за успешно изпращане.

### 4) Тест с реален генератор

- Свържи кабела според pinout-а на генератора.
- Провери, че генераторът очаква ASCII команда с точно 39 байта.
- Натисни **„Изпрати към генератор“**.

### 5) Ако не тръгва

- Провери дали правилният COM порт не е зает от друга програма.
- Провери кабела (TX/RX/GND), включително дали не е нужен null modem.
- Потвърди отново серийните настройки: `4800, 8, Even, 1, None`.
- Ако устройството иска CR/LF след payload-а, трябва да се добави допълнително (в момента се пращат само 39 ASCII байта).

> Забележка: проектът е `net8.0-windows` и е предназначен за Windows 11.
