window.pulsopc = {
    getToken: function () {
        let token = localStorage.getItem("pulsopc.connection-token");
        if (!token) {
            token = crypto.randomUUID();
            localStorage.setItem("pulsopc.connection-token", token);
        }
        return token;
    }
};
