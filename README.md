# Scratch Debugging Learning Platform สำหรับ Windows

<img src="assets/icon.png" width="96" alt="ไอคอนโปรแกรม">

โปรแกรมฝึกหาและแก้จุดผิดของโปรแกรม Scratch วิชาวิทยาการคำนวณ ป.4

## ติดตั้ง

1. ดาวน์โหลด `ScratchDebugging-Setup.exe` จากหน้า [Releases](../../releases/latest)
2. เปิดไฟล์ แล้วกด **ติดตั้ง** ไม่ต้องใช้สิทธิ์ผู้ดูแลเครื่อง
3. ถ้า Windows ขึ้นว่า "Windows protected your PC" แปลว่าไฟล์ยังไม่ได้ลงลายเซ็นดิจิทัล ให้ตรวจว่าดาวน์โหลดจากหน้านี้จริง แล้วกด **More info** → **Run anyway**

ใช้ได้กับ Windows 10 และ 11 ที่มี Microsoft Edge WebView2 Runtime ถ้าเครื่องยังไม่มี โปรแกรมจะพาไปหน้าดาวน์โหลดของ Microsoft

## การซิงค์ข้อมูล

โปรแกรมใช้ข้อมูลออนไลน์ชุดเดียวกับเว็บ คะแนนและงานที่ส่งจึงตรงกันทุกเครื่องทันที **ต้องต่ออินเทอร์เน็ตขณะใช้งาน** ตอนออฟไลน์ยังบันทึกงานไม่ได้ แถบล่างของโปรแกรมบอกสถานะตลอด และโปรแกรมจะเชื่อมต่อใหม่เองเมื่ออินเทอร์เน็ตกลับมา

## ที่มาของระบบ

ระบบออนไลน์สร้างด้วย Google Apps Script โดยผู้จัดทำคลังนี้ ไม่ใช่ผลิตภัณฑ์ของ Google และ Google ไม่ได้รับรอง

## ปุ่มลัด

| ปุ่ม | ผล |
| --- | --- |
| F5 | โหลดใหม่ |
| F11 | เต็มจอ กดอีกครั้งหรือ Esc เพื่อออก |

## ถอนการติดตั้ง

การตั้งค่า Windows → แอป → Scratch Debugging Learning Platform → ถอนการติดตั้ง ข้อมูลบนระบบออนไลน์ไม่ถูกลบ

## สร้างจากซอร์ส

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

ไฟล์ใน `lib` มาจาก NuGet `Microsoft.Web.WebView2` 1.0.4443.33 ของ Microsoft ดูเงื่อนไขใน `lib/WebView2-LICENSE.txt`
