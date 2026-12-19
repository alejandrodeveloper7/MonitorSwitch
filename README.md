# MonitorSwitch

Una ventanita para Windows 11 que cambia la configuración de los monitores con un clic: qué monitores están encendidos, cuál es el principal, dónde va cada uno y a qué resolución y frecuencia funcionan.

Los modos se crean, editan y borran desde la propia app (botón **⚙ Editar**) y se guardan en `modos.json`, al lado del `.exe`.

## Descargar

Cada push a `main` publica un release nuevo. Baja el `MonitorSwitch.zip` del último release, descomprímelo y abre `MonitorSwitch.exe`.
Como el programa no está firmado, la primera vez Windows SmartScreen puede avisar: pulsa *Más información* y luego *Ejecutar de todas formas*.

## Compilar a mano

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

Deja el ejecutable en `dist/MonitorSwitch.exe`. Usa el compilador `csc.exe` que trae Windows, así que no hace falta instalar nada.
