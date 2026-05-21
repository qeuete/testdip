document.addEventListener('DOMContentLoaded', () => {
    const deliveryDateInput = document.getElementById('deliveryDate');
    if (deliveryDateInput) {
        const tomorrow = new Date();
        tomorrow.setDate(tomorrow.getDate() + 1); 
        const minDate = tomorrow.toISOString().split('T')[0]; 
        deliveryDateInput.min = minDate;

        deliveryDateInput.value = minDate;
    }

    const submitBtn = document.getElementById('submit-order');
    if (!submitBtn) return;

    submitBtn.addEventListener('click', async (e) => {
        e.preventDefault();

        const addressId = parseInt(document.querySelector('select[name="AddressId"]').value);
        const cardId = parseInt(document.querySelector('select[name="CardId"]').value);
        const slotId = parseInt(document.querySelector('select[name="DeliverySlotId"]').value);
        const deliveryDate = document.querySelector('input[name="DeliveryDate"]').value;
        const userId = parseInt(document.body.dataset.userid);

        if (!addressId || !cardId || !slotId || !userId || !deliveryDate) {
            alert("Пожалуйста, заполните все поля.");
            return;
        }

        const selectedDate = new Date(deliveryDate);
        const tomorrow = new Date();
        tomorrow.setHours(0, 0, 0, 0);
        tomorrow.setDate(tomorrow.getDate() + 1);

        if (selectedDate < tomorrow) {
            alert("Выберите дату не раньше завтрашнего дня.");
            return;
        }

        const url = `http://localhost:5254/api/Orders/from-cart/${userId}`;

        try {
            const response = await fetch(url, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ addressId, cardId, slotId, deliveryDate })
            });

            if (response.ok) {
                alert("Заказ успешно оформлен!");
                window.location.href = "/Catalog";
            } else {
                const error = await response.text();
                alert("Ошибка оформления заказа:\n" + error);
            }
        } catch (err) {
            alert("Сетевая ошибка: " + err.message);
        }
    });

    function validateStepOne() {
        const addr = document.querySelector('[name="AddressId"]').value;
        if (!addr || addr <= 0) {
            alert("Пожалуйста, выберите адрес доставки");
            return;
        }
        new bootstrap.Modal(document.getElementById('cardModal')).show();
    }

    function submitOrder() {
        const cardNum = document.getElementById('cardNum').value;
        const cardExp = document.getElementById('cardExp').value;
        const cardCvv = document.getElementById('cardCvv').value;
        let isValid = true;

        document.querySelectorAll('.text-danger').forEach(e => e.innerText = '');

        if (!/^\d{16}$/.test(cardNum)) {
            document.getElementById('cardNumErr').innerText = "Введите 16 цифр номера";
            isValid = false;
        }

        const expRegex = /^(0[1-9]|1[0-2])\/([0-9]{2})$/;
        const match = cardExp.match(expRegex);
        if (!match) {
            document.getElementById('cardExpErr').innerText = "Формат 04/26";
            isValid = false;
        } else {
            const year = parseInt(match[2]);
            if (year > 40) {
                document.getElementById('cardExpErr').innerText = "Год не более 40";
                isValid = false;
            }
        }

        if (!/^\d{3}$/.test(cardCvv)) {
            document.getElementById('cardCvvErr').innerText = "3 цифры";
            isValid = false;
        }

        if (isValid) {
            const form = document.getElementById('mainOrderForm');

            appendHidden(form, "CardNumber", cardNum);
            appendHidden(form, "ExpiryDate", cardExp);
            appendHidden(form, "CVV", cardCvv);

            form.submit();
        }
    }

    function appendHidden(form, name, value) {
        let input = document.createElement("input");
        input.type = "hidden";
        input.name = name;
        input.value = value;
        form.appendChild(input);
    }
});
