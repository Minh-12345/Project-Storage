# Receptionist Use Case Diagram

```mermaid
graph TB
    %% Actors
    R[👨‍💼 Receptionist]
    
    %% System Boundary
    subgraph "Hotel Booking System"
        %% Authentication Use Cases
        UC1[🔐 Login]
        UC2[🔓 Logout]
        
        %% Dashboard Use Cases
        UC3[📊 View Dashboard]
        UC4[📈 View Daily Statistics]
        
        %% Check-In Management
        UC5[📥 Manage Check-In]
        UC6[✅ Process Check-In]
        UC7[📋 View Check-In List]
        
        %% Check-Out Management
        UC8[📤 Manage Check-Out]
        UC9[✅ Process Check-Out]
        UC10[📋 View Check-Out List]
        
        %% Booking Management
        UC11[📝 Manage Bookings]
        UC12[✅ Confirm Booking]
        UC13[❌ Cancel Booking]
        UC14[🔍 Search Bookings]
        
        %% Room Management
        UC15[🛏️ Manage Room Status]
        UC16[🔄 Update Room Status]
        UC17[👁️ View Room Availability]
        UC18[🔧 Set Room Maintenance]
        
        %% Payment Management
        UC19[💰 View Payments]
        UC20[📄 View Payment Details]
        
        %% Customer Information
        UC21[👤 View Customer Info]
        UC22[📞 View Customer Contact]
        
        %% Reporting
        UC23[📊 Generate Daily Report]
        UC24[🖨️ Print Report]
        UC25[📈 View Statistics Report]
        UC26[📅 Filter Reports by Date]
    end
    
    %% Actor to Use Case Associations
    R --> UC1
    R --> UC2
    R --> UC3
    R --> UC5
    R --> UC8
    R --> UC11
    R --> UC15
    R --> UC19
    R --> UC21
    R --> UC23
    
    %% Include Relationships
    UC3 -.->|<<include>>| UC4
    UC5 -.->|<<include>>| UC6
    UC5 -.->|<<include>>| UC7
    UC8 -.->|<<include>>| UC9
    UC8 -.->|<<include>>| UC10
    UC11 -.->|<<include>>| UC12
    UC11 -.->|<<include>>| UC13
    UC11 -.->|<<include>>| UC14
    UC15 -.->|<<include>>| UC16
    UC15 -.->|<<include>>| UC17
    UC15 -.->|<<include>>| UC18
    UC19 -.->|<<include>>| UC20
    UC21 -.->|<<include>>| UC22
    UC23 -.->|<<include>>| UC24
    UC23 -.->|<<include>>| UC25
    UC23 -.->|<<include>>| UC26
    
    %% Extend Relationships
    UC14 -.->|<<extend>>| UC11
    UC18 -.->|<<extend>>| UC16
    UC22 -.->|<<extend>>| UC21
    UC26 -.->|<<extend>>| UC23

    %% Styling
    classDef actor fill:#e1f5fe,stroke:#01579b,stroke-width:2px,color:#000
    classDef usecase fill:#f3e5f5,stroke:#4a148c,stroke-width:1px,color:#000
    classDef system fill:#e8f5e8,stroke:#2e7d32,stroke-width:2px,color:#000
    
    class R actor
    class UC1,UC2,UC3,UC4,UC5,UC6,UC7,UC8,UC9,UC10,UC11,UC12,UC13,UC14,UC15,UC16,UC17,UC18,UC19,UC20,UC21,UC22,UC23,UC24,UC25,UC26 usecase
```

## Receptionist Use Cases Description

### 🔐 Authentication
- **Login**: Receptionist đăng nhập vào hệ thống
- **Logout**: Đăng xuất khỏi hệ thống

### 📊 Dashboard & Statistics
- **View Dashboard**: Xem trang chính với thông tin tổng quan
- **View Daily Statistics**: Xem thống kê chi tiết trong ngày

### 📥 Check-In Management
- **Manage Check-In**: Quản lý quy trình check-in
- **Process Check-In**: Thực hiện check-in cho khách
- **View Check-In List**: Xem danh sách check-in trong ngày

### 📤 Check-Out Management
- **Manage Check-Out**: Quản lý quy trình check-out
- **Process Check-Out**: Thực hiện check-out cho khách
- **View Check-Out List**: Xem danh sách check-out trong ngày

### 📝 Booking Management
- **Manage Bookings**: Quản lý các booking
- **Confirm Booking**: Xác nhận booking đang pending
- **Cancel Booking**: Hủy booking với lý do
- **Search Bookings**: Tìm kiếm booking theo tiêu chí

### 🛏️ Room Management
- **Manage Room Status**: Quản lý trạng thái phòng
- **Update Room Status**: Cập nhật trạng thái phòng (Available/Occupied/Maintenance)
- **View Room Availability**: Xem tình trạng phòng trống
- **Set Room Maintenance**: Đặt phòng vào trạng thái bảo trì

### 💰 Payment Management
- **View Payments**: Xem danh sách thanh toán
- **View Payment Details**: Xem chi tiết thanh toán

### 👤 Customer Information
- **View Customer Info**: Xem thông tin khách hàng
- **View Customer Contact**: Xem thông tin liên hệ khách hàng

### 📊 Reporting
- **Generate Daily Report**: Tạo báo cáo hàng ngày
- **Print Report**: In báo cáo
- **View Statistics Report**: Xem báo cáo thống kê
- **Filter Reports by Date**: Lọc báo cáo theo ngày

## Relationships

### Include Relationships (<<include>>)
- Dashboard includes viewing daily statistics
- Check-in management includes processing and viewing lists
- Check-out management includes processing and viewing lists
- Booking management includes confirm, cancel, and search functions
- Room management includes update status and view availability
- Payment viewing includes viewing details
- Customer info includes contact information
- Report generation includes print and statistics functions

### Extend Relationships (<<extend>>)
- Search bookings extends booking management (optional feature)
- Set maintenance extends update room status (optional operation)
- View customer contact extends view customer info (additional information)
- Filter by date extends report generation (optional filtering)

## Implementation Status: ✅ COMPLETED
All use cases have been implemented in the Hotel Booking System with full functionality for the Receptionist role.
