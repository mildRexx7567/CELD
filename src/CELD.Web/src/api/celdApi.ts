import axios from "axios";

export const celdApi = axios.create({
  baseURL: import.meta.env.VITE_API_URL
    || "http://localhost:5091/api"
});